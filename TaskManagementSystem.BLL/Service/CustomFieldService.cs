
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.DAL.Seed;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class CustomFieldService : ICustomFieldService
{
    private static readonly string[] AllowedTypes =
    {
        "Text", "Number", "Date", "Checkbox", "Dropdown"
    };

    private readonly ICustomFieldRepository _fields;
    private readonly ICustomFieldAllowedValueRepository _values;
    private readonly IProjectRepository _projects;
    private readonly IPermissionChecker _permissions;
    private readonly IUnitOfWork _uow;

    public CustomFieldService(
        ICustomFieldRepository fields,
        ICustomFieldAllowedValueRepository values,
        IProjectRepository projects,
        IPermissionChecker permissions,
        IUnitOfWork uow)
    {
        _fields = fields;
        _values = values;
        _projects = projects;
        _permissions = permissions;
        _uow = uow;
    }

    public async Task<IReadOnlyList<CustomFieldDto>> GetByProjectAsync(
        string userId, int projectId)
    {
        if (!await CanManageAsync(userId, projectId))
            return new List<CustomFieldDto>();

        var fields = await _fields.GetByProjectAsync(projectId);
        var result = new List<CustomFieldDto>();

        foreach (var field in fields)
        {
            var allowedValues = await _values.GetByFieldAsync(field.Id);

            result.Add(new CustomFieldDto
            {
                Id = field.Id,
                ProjectId = field.ProjectId,
                Name = field.Name,
                DataType = field.DataType,
                AllowedValues = allowedValues.Select(v => v.Value).ToList()
            });
        }

        return result;
    }

    public async Task<CustomFieldFormDto?> GetForEditAsync(
        string userId, int fieldId)
    {
        var field = await _fields.GetByIdAsync(fieldId);
        if (field == null || !await CanManageAsync(userId, field.ProjectId))
            return null;

        var values = await _values.GetByFieldAsync(fieldId);

        return new CustomFieldFormDto
        {
            Id = field.Id,
            ProjectId = field.ProjectId,
            Name = field.Name,
            DataType = field.DataType,
            AllowedValuesText = string.Join(
                Environment.NewLine, values.Select(v => v.Value))
        };
    }

    public async Task<ServiceResult<int>> CreateAsync(
        string userId, CustomFieldFormDto form)
    {
        var project = await _projects.GetByIdAsync(form.ProjectId);

        if (project == null)
            return ServiceResult<int>.Fail("Project not found.");

        if (!await CanManageAsync(userId, form.ProjectId))
            return ServiceResult<int>.Fail("You do not have permission to manage custom fields.");

        if (project.IsArchived)
            return ServiceResult<int>.Fail("Archived projects cannot be modified.");

        var validation = Validate(form);
        if (validation != null)
            return ServiceResult<int>.Fail(validation.Error!, validation.ErrorField);

        var name = form.Name.Trim();

        if (await _fields.NameExistsInProjectAsync(form.ProjectId, name))
            return ServiceResult<int>.Fail(
                "A custom field with this name already exists.",
                nameof(form.Name));

        var field = new CustomField
        {
            ProjectId = form.ProjectId,
            Name = name,
            DataType = form.DataType
        };

        await _fields.AddAsync(field);
        await _uow.SaveChangesAsync();

        foreach (var value in ParseValues(form.AllowedValuesText))
        {
            await _values.AddAsync(new CustomFieldAllowedValue
            {
                CustomFieldId = field.Id,
                Value = value
            });
        }

        await _uow.SaveChangesAsync();

        return ServiceResult<int>.Ok(field.Id);
    }

    public async Task<ServiceResult> UpdateAsync(
        string userId, int fieldId, CustomFieldFormDto form)
    {
        var field = await _fields.GetByIdAsync(fieldId);

        if (field == null)
            return ServiceResult.Fail("Custom field not found.");

        if (!await CanManageAsync(userId, field.ProjectId))
            return ServiceResult.Fail("You do not have permission to manage custom fields.");

        var project = await _projects.GetByIdAsync(field.ProjectId);

        if (project == null || project.IsArchived)
            return ServiceResult.Fail("This project cannot be modified.");

        if (form.ProjectId != field.ProjectId)
            return ServiceResult.Fail("The field cannot be moved to another project.");

        var validation = Validate(form);
        if (validation != null)
            return validation;

        var name = form.Name.Trim();

        if (await _fields.NameExistsInProjectAsync(
            field.ProjectId, name, fieldId))
        {
            return ServiceResult.Fail(
                "A custom field with this name already exists.",
                nameof(form.Name));
        }

        var hasTaskValues = await _uow.Repository<TaskCustomFieldValue>()
            .AnyAsync(v => v.CustomFieldId == fieldId);

        if (hasTaskValues && field.DataType != form.DataType)
        {
            return ServiceResult.Fail(
                "You cannot change the field type after it has been used by tasks.",
                nameof(form.DataType));
        }

        field.Name = name;
        field.DataType = form.DataType;

        _fields.Update(field);

        await _values.RemoveAllByFieldAsync(fieldId);

        foreach (var value in ParseValues(form.AllowedValuesText))
        {
            await _values.AddAsync(new CustomFieldAllowedValue
            {
                CustomFieldId = fieldId,
                Value = value
            });
        }

        await _uow.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(
        string userId, int fieldId)
    {
        var field = await _fields.GetByIdAsync(fieldId);

        if (field == null)
            return ServiceResult.Fail("Custom field not found.");

        if (!await CanManageAsync(userId, field.ProjectId))
            return ServiceResult.Fail("You do not have permission to manage custom fields.");

        var project = await _projects.GetByIdAsync(field.ProjectId);

        if (project == null || project.IsArchived)
            return ServiceResult.Fail("This project cannot be modified.");

        var isUsed = await _uow.Repository<TaskCustomFieldValue>()
            .AnyAsync(v => v.CustomFieldId == fieldId);

        if (isUsed)
        {
            return ServiceResult.Fail(
                "This field is already used by tasks and cannot be deleted.");
        }

        await _values.RemoveAllByFieldAsync(fieldId);
        _fields.Remove(field);

        await _uow.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    private async Task<bool> CanManageAsync(string userId, int projectId)
    {
        var project = await _projects.GetByIdAsync(projectId);
        if (project == null)
            return false;

        return await _permissions.HasPermissionAsync(
            userId,
            PermissionNames.ProjectEdit,
            workspaceId: project.WorkspaceId);
    }

    private static ServiceResult? Validate(CustomFieldFormDto form)
    {
        if (string.IsNullOrWhiteSpace(form.Name))
            return ServiceResult.Fail("Field name is required.", nameof(form.Name));

        if (form.Name.Trim().Length > 100)
            return ServiceResult.Fail("Field name cannot exceed 100 characters.", nameof(form.Name));

        if (!AllowedTypes.Contains(form.DataType))
            return ServiceResult.Fail("Invalid custom field type.", nameof(form.DataType));

        var values = ParseValues(form.AllowedValuesText);

        if (form.DataType == "Dropdown" && values.Count == 0)
            return ServiceResult.Fail(
                "Add at least one allowed value for a Dropdown field.",
                nameof(form.AllowedValuesText));

        if (form.DataType != "Dropdown" && values.Count > 0)
            return ServiceResult.Fail(
                "Allowed values are only supported for Dropdown fields.",
                nameof(form.AllowedValuesText));

        if (values.Any(v => v.Length > 200))
            return ServiceResult.Fail(
                "Each allowed value cannot exceed 200 characters.",
                nameof(form.AllowedValuesText));

        if (values.Distinct(StringComparer.OrdinalIgnoreCase).Count() != values.Count)
            return ServiceResult.Fail(
                "Allowed values must be unique.",
                nameof(form.AllowedValuesText));

        return null;
    }

    private static List<string> ParseValues(string? text)
    {
        return (text ?? string.Empty)
            .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(v => v.Trim())
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}

