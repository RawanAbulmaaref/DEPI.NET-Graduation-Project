
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.DAL.Seed;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class TaskTemplateService : ITaskTemplateService
{
    private static readonly string[] AllowedPriorities =
    {
        "Low", "Medium", "High", "Urgent"
    };

    private static readonly string[] AllowedRecurrenceTypes =
    {
        "None", "Daily", "Weekly", "Monthly", "Yearly"
    };

    private readonly ITaskTemplateRepository _templates;
    private readonly ITaskTemplateChecklistItemRepository _checklistItems;
    private readonly IProjectRepository _projects;
    private readonly IPermissionChecker _permissions;
    private readonly IUnitOfWork _uow;

    public TaskTemplateService(
        ITaskTemplateRepository templates,
        ITaskTemplateChecklistItemRepository checklistItems,
        IProjectRepository projects,
        IPermissionChecker permissions,
        IUnitOfWork uow)
    {
        _templates = templates;
        _checklistItems = checklistItems;
        _projects = projects;
        _permissions = permissions;
        _uow = uow;
    }

    public async Task<IReadOnlyList<TaskTemplateDto>> GetByProjectAsync(
        string userId,
        int projectId)
    {
        if (!await CanManageAsync(userId, projectId))
            return new List<TaskTemplateDto>();

        var templates = await _templates.GetByProjectAsync(projectId);
        var result = new List<TaskTemplateDto>();

        foreach (var template in templates)
        {
            var items = await _checklistItems.GetByTemplateAsync(template.Id);

            result.Add(MapToDto(template, items));
        }

        return result;
    }

    public async Task<TaskTemplateFormDto?> GetForEditAsync(
        string userId,
        int templateId)
    {
        var template = await _templates.GetWithChecklistAsync(templateId);

        if (template == null ||
            !await CanManageAsync(userId, template.ProjectId))
        {
            return null;
        }

        return new TaskTemplateFormDto
        {
            ProjectId = template.ProjectId,
            Name = template.Name,
            DefaultTitle = template.DefaultTitle,
            DefaultDescription = template.DefaultDescription,
            DefaultPriority = template.DefaultPriority ?? "Medium",
            DefaultEstimatedHours = template.DefaultEstimatedHours,
            RecurrenceType = template.RecurrenceType,
            RecurrenceInterval = template.RecurrenceInterval,
            ChecklistItemsText = string.Join(
                Environment.NewLine,
                template.ChecklistItems
                    .OrderBy(i => i.Position)
                    .Select(i => i.Title))
        };
    }

    public async Task<ServiceResult<int>> CreateAsync(
        string userId,
        TaskTemplateFormDto form)
    {
        var project = await _projects.GetByIdAsync(form.ProjectId);

        if (project == null)
            return ServiceResult<int>.Fail("Project not found.");

        if (!await CanManageAsync(userId, form.ProjectId))
        {
            return ServiceResult<int>.Fail(
                "You do not have permission to manage task templates.");
        }

        if (project.IsArchived)
            return ServiceResult<int>.Fail(
                "Archived projects cannot be modified.");

        var validation = Validate(form);

        if (validation != null)
            return ServiceResult<int>.Fail(
                validation.Error!,
                validation.ErrorField);

        var name = form.Name.Trim();

        if (await _templates.NameExistsInProjectAsync(
            form.ProjectId, name))
        {
            return ServiceResult<int>.Fail(
                "A task template with this name already exists.",
                nameof(form.Name));
        }

        var template = new TaskTemplate
        {
            ProjectId = form.ProjectId,
            Name = name,
            DefaultTitle = Normalize(form.DefaultTitle),
            DefaultDescription = Normalize(form.DefaultDescription),
            DefaultPriority = Normalize(form.DefaultPriority) ?? "Medium",
            DefaultEstimatedHours = form.DefaultEstimatedHours,
            RecurrenceType = NormalizeRecurrence(form.RecurrenceType),
            RecurrenceInterval = NormalizeRecurrence(form.RecurrenceType) == null
                ? null
                : form.RecurrenceInterval
        };

        await _templates.AddAsync(template);
        await _uow.SaveChangesAsync();

        await SaveChecklistItemsAsync(
            template.Id,
            form.ChecklistItemsText);

        await _uow.SaveChangesAsync();

        return ServiceResult<int>.Ok(template.Id);
    }

    public async Task<ServiceResult> UpdateAsync(
        string userId,
        int templateId,
        TaskTemplateFormDto form)
    {
        var template = await _templates.GetByIdAsync(templateId);

        if (template == null)
            return ServiceResult.Fail("Task template not found.");

        if (!await CanManageAsync(userId, template.ProjectId))
        {
            return ServiceResult.Fail(
                "You do not have permission to manage task templates.");
        }

        var project = await _projects.GetByIdAsync(template.ProjectId);

        if (project == null || project.IsArchived)
            return ServiceResult.Fail(
                "This project cannot be modified.");

        if (form.ProjectId != template.ProjectId)
        {
            return ServiceResult.Fail(
                "The template cannot be moved to another project.");
        }

        var validation = Validate(form);

        if (validation != null)
            return validation;

        var name = form.Name.Trim();

        if (await _templates.NameExistsInProjectAsync(
            template.ProjectId, name, templateId))
        {
            return ServiceResult.Fail(
                "A task template with this name already exists.",
                nameof(form.Name));
        }

        template.Name = name;
        template.DefaultTitle = Normalize(form.DefaultTitle);
        template.DefaultDescription = Normalize(form.DefaultDescription);
        template.DefaultPriority = Normalize(form.DefaultPriority) ?? "Medium";
        template.DefaultEstimatedHours = form.DefaultEstimatedHours;
        template.RecurrenceType = NormalizeRecurrence(form.RecurrenceType);
        template.RecurrenceInterval =
            template.RecurrenceType == null ? null : form.RecurrenceInterval;

        _templates.Update(template);

        await _checklistItems.RemoveAllByTemplateAsync(templateId);

        await SaveChecklistItemsAsync(
            templateId,
            form.ChecklistItemsText);

        await _uow.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(
        string userId,
        int templateId)
    {
        var template = await _templates.GetByIdAsync(templateId);

        if (template == null)
            return ServiceResult.Fail("Task template not found.");

        if (!await CanManageAsync(userId, template.ProjectId))
        {
            return ServiceResult.Fail(
                "You do not have permission to manage task templates.");
        }

        var project = await _projects.GetByIdAsync(template.ProjectId);

        if (project == null || project.IsArchived)
            return ServiceResult.Fail(
                "This project cannot be modified.");

        var isUsed = await _uow.Repository<TaskItem>()
            .AnyAsync(task => task.TaskTemplateId == templateId);

        if (isUsed)
        {
            return ServiceResult.Fail(
                "This template is already used by tasks and cannot be deleted.");
        }

        await _checklistItems.RemoveAllByTemplateAsync(templateId);
        _templates.Remove(template);

        await _uow.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    private async Task<bool> CanManageAsync(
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

    private static ServiceResult? Validate(TaskTemplateFormDto form)
    {
        if (string.IsNullOrWhiteSpace(form.Name))
        {
            return ServiceResult.Fail(
                "Template name is required.",
                nameof(form.Name));
        }

        if (form.Name.Trim().Length > 100)
        {
            return ServiceResult.Fail(
                "Template name cannot exceed 100 characters.",
                nameof(form.Name));
        }

        if (!string.IsNullOrWhiteSpace(form.DefaultTitle) &&
            form.DefaultTitle.Trim().Length > 200)
        {
            return ServiceResult.Fail(
                "Default title cannot exceed 200 characters.",
                nameof(form.DefaultTitle));
        }

        if (!string.IsNullOrWhiteSpace(form.DefaultPriority) &&
            !AllowedPriorities.Contains(
                form.DefaultPriority,
                StringComparer.OrdinalIgnoreCase))
        {
            return ServiceResult.Fail(
                "Invalid priority. Choose Low, Medium, High or Urgent.",
                nameof(form.DefaultPriority));
        }

        if (form.DefaultEstimatedHours < 0)
        {
            return ServiceResult.Fail(
                "Estimated hours cannot be negative.",
                nameof(form.DefaultEstimatedHours));
        }

        var recurrence = NormalizeRecurrence(form.RecurrenceType);

        if (recurrence != null &&
            !AllowedRecurrenceTypes.Contains(
                recurrence,
                StringComparer.OrdinalIgnoreCase))
        {
            return ServiceResult.Fail(
                "Invalid recurrence type.",
                nameof(form.RecurrenceType));
        }

        if (recurrence != null &&
            (form.RecurrenceInterval == null ||
             form.RecurrenceInterval <= 0))
        {
            return ServiceResult.Fail(
                "Recurrence interval must be greater than zero.",
                nameof(form.RecurrenceInterval));
        }

        var items = ParseChecklistItems(form.ChecklistItemsText);

        if (items.Any(item => item.Length > 200))
        {
            return ServiceResult.Fail(
                "Each checklist item cannot exceed 200 characters.",
                nameof(form.ChecklistItemsText));
        }

        if (items.Count > 50)
        {
            return ServiceResult.Fail(
                "A template cannot have more than 50 checklist items.",
                nameof(form.ChecklistItemsText));
        }

        return null;
    }

    private async Task SaveChecklistItemsAsync(
        int templateId,
        string? checklistText)
    {
        var items = ParseChecklistItems(checklistText);

        for (int i = 0; i < items.Count; i++)
        {
            await _checklistItems.AddAsync(
                new TaskTemplateChecklistItem
                {
                    TaskTemplateId = templateId,
                    Title = items[i],
                    Position = i
                });
        }
    }

    private static List<string> ParseChecklistItems(string? text)
    {
        return (text ?? string.Empty)
            .Split(new[] { '\r', '\n' },
                StringSplitOptions.RemoveEmptyEntries)
            .Select(item => item.Trim())
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .ToList();
    }

    private static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static string? NormalizeRecurrence(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            value.Equals("None", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return value.Trim();
    }

    private static TaskTemplateDto MapToDto(
        TaskTemplate template,
        IReadOnlyList<TaskTemplateChecklistItem> items)
    {
        return new TaskTemplateDto
        {
            Id = template.Id,
            ProjectId = template.ProjectId,
            Name = template.Name,
            DefaultTitle = template.DefaultTitle,
            DefaultDescription = template.DefaultDescription,
            DefaultPriority = template.DefaultPriority,
            DefaultEstimatedHours = template.DefaultEstimatedHours,
            RecurrenceType = template.RecurrenceType,
            RecurrenceInterval = template.RecurrenceInterval,
            ChecklistItems = items
                .OrderBy(item => item.Position)
                .Select(item => item.Title)
                .ToList()
        };
    }
}
