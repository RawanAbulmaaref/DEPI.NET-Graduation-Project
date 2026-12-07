
using System.Text.RegularExpressions;
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.DAL.Seed;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class LabelService : ILabelService
{
    private readonly ILabelRepository _labels;
    private readonly IProjectRepository _projects;
    private readonly IPermissionChecker _permissions;
    private readonly IUnitOfWork _uow;

    public LabelService(
        ILabelRepository labels,
        IProjectRepository projects,
        IPermissionChecker permissions,
        IUnitOfWork uow)
    {
        _labels = labels;
        _projects = projects;
        _permissions = permissions;
        _uow = uow;
    }

    public async Task<IReadOnlyList<LabelDto>> GetByProjectAsync(
        string userId,
        int projectId)
    {
        if (!await CanAccessProjectAsync(userId, projectId))
            return new List<LabelDto>();

        var labels = await _labels.GetByProjectAsync(projectId);

        return labels.Select(ToDto).ToList();
    }

    public async Task<LabelFormDto?> GetForEditAsync(
        string userId,
        int labelId)
    {
        var label = await _labels.GetByIdAsync(labelId);

        if (label == null ||
            !await CanAccessProjectAsync(userId, label.ProjectId))
        {
            return null;
        }

        return new LabelFormDto
        {
            ProjectId = label.ProjectId,
            Name = label.Name,
            Color = label.Color,
            Description = label.Description
        };
    }

    public async Task<ServiceResult<int>> CreateAsync(
        string userId,
        LabelFormDto form)
    {
        if (form == null || form.ProjectId <= 0)
            return ServiceResult<int>.Fail("Invalid project.");

        var project = await _projects.GetByIdAsync(form.ProjectId);

        if (project == null)
            return ServiceResult<int>.Fail("Project not found.");

        if (!await CanAccessProjectAsync(userId, form.ProjectId))
            return ServiceResult<int>.Fail(
                "You do not have permission to manage labels.");

        if (project.IsArchived)
            return ServiceResult<int>.Fail(
                "Archived projects cannot be modified.");

        var validation = Validate(form);

        if (validation != null)
            return ServiceResult<int>.Fail(
                validation.Error!,
                validation.ErrorField);

        var name = form.Name.Trim();

        if (await _labels.NameExistsInProjectAsync(
            form.ProjectId, name))
        {
            return ServiceResult<int>.Fail(
                "A label with this name already exists.",
                nameof(form.Name));
        }

        var label = new Label
        {
            ProjectId = form.ProjectId,
            Name = name,
            Color = NormalizeColor(form.Color),
            Description = Clean(form.Description)
        };

        await _labels.AddAsync(label);
        await _uow.SaveChangesAsync();

        return ServiceResult<int>.Ok(label.Id);
    }

    public async Task<ServiceResult> UpdateAsync(
        string userId,
        int labelId,
        LabelFormDto form)
    {
        var label = await _labels.GetByIdAsync(labelId);

        if (label == null)
            return ServiceResult.Fail("Label not found.");

        if (form == null || form.ProjectId != label.ProjectId)
            return ServiceResult.Fail(
                "A label cannot be moved to another project.");

        var project = await _projects.GetByIdAsync(label.ProjectId);

        if (project == null || project.IsArchived)
            return ServiceResult.Fail(
                "This project cannot be modified.");

        if (!await CanAccessProjectAsync(userId, label.ProjectId))
            return ServiceResult.Fail(
                "You do not have permission to manage labels.");

        var validation = Validate(form);

        if (validation != null)
            return validation;

        var name = form.Name.Trim();

        if (await _labels.NameExistsInProjectAsync(
            label.ProjectId, name, labelId))
        {
            return ServiceResult.Fail(
                "A label with this name already exists.",
                nameof(form.Name));
        }

        label.Name = name;
        label.Color = NormalizeColor(form.Color);
        label.Description = Clean(form.Description);

        _labels.Update(label);

        await _uow.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(
        string userId,
        int labelId)
    {
        var label = await _labels.GetByIdAsync(labelId);

        if (label == null)
            return ServiceResult.Fail("Label not found.");

        var project = await _projects.GetByIdAsync(label.ProjectId);

        if (project == null || project.IsArchived)
            return ServiceResult.Fail(
                "This project cannot be modified.");

        if (!await CanAccessProjectAsync(userId, label.ProjectId))
            return ServiceResult.Fail(
                "You do not have permission to manage labels.");

        // Do not delete a label that is already assigned to tasks.
        var isUsed = await _uow.Repository<TaskLabel>()
            .AnyAsync(x => x.LabelId == labelId);

        if (isUsed)
        {
            return ServiceResult.Fail(
                "This label is assigned to tasks and cannot be deleted.");
        }

        _labels.Remove(label);

        await _uow.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    private async Task<bool> CanAccessProjectAsync(
        string userId,
        int projectId)
    {
        var project = await _projects.GetByIdAsync(projectId);

        if (project == null)
            return false;

        return await _permissions.HasPermissionAsync(
            userId,
            PermissionNames.ProjectEdit,
            workspaceId: project.WorkspaceId);
    }

    private static ServiceResult? Validate(LabelFormDto form)
    {
        if (string.IsNullOrWhiteSpace(form.Name))
            return ServiceResult.Fail(
                "Label name is required.",
                nameof(form.Name));

        if (form.Name.Trim().Length > 50)
            return ServiceResult.Fail(
                "Label name cannot exceed 50 characters.",
                nameof(form.Name));

        if (!IsValidColor(form.Color))
            return ServiceResult.Fail(
                "Enter a valid HEX color, for example #FF5733.",
                nameof(form.Color));

        if (form.Description?.Length > 200)
            return ServiceResult.Fail(
                "Description cannot exceed 200 characters.",
                nameof(form.Description));

        return null;
    }

    private static bool IsValidColor(string? color)
    {
        return !string.IsNullOrWhiteSpace(color) &&
               Regex.IsMatch(color, "^#[0-9A-Fa-f]{6}$");
    }

    private static string NormalizeColor(string color)
        => color.ToUpperInvariant();

    private static string? Clean(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static LabelDto ToDto(Label label)
    {
        return new LabelDto
        {
            Id = label.Id,
            ProjectId = label.ProjectId,
            Name = label.Name,
            Color = label.Color,
            Description = label.Description
        };
    }
}
