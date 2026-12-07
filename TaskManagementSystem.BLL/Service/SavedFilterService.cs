
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.DAL.Seed;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class SavedFilterService : ISavedFilterService
{
    private readonly ISavedFilterRepository _filters;
    private readonly IProjectRepository _projects;
    private readonly ITaskItemRepository _tasks;
    private readonly IPermissionChecker _permissions;
    private readonly IUnitOfWork _uow;

    public SavedFilterService(
        ISavedFilterRepository filters,
        IProjectRepository projects,
        ITaskItemRepository tasks,
        IPermissionChecker permissions,
        IUnitOfWork uow)
    {
        _filters = filters;
        _projects = projects;
        _tasks = tasks;
        _permissions = permissions;
        _uow = uow;
    }

    public async Task<IReadOnlyList<SavedFilterDto>> GetVisibleAsync(
        string userId,
        int? projectId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return new List<SavedFilterDto>();

        IReadOnlyList<SavedFilter> filters;

        if (projectId.HasValue)
        {
            if (projectId.Value <= 0 ||
                !await CanViewProjectAsync(userId, projectId.Value))
            {
                return new List<SavedFilterDto>();
            }

            filters = await _filters.GetVisibleAsync(
                userId,
                projectId,
                FilterSharingScopes.Project);
        }
        else
        {
            filters = await _filters.GetByUserAsync(userId);
        }

        return filters.Select(filter => new SavedFilterDto
        {
            Id = filter.Id,
            ProjectId = filter.ProjectId,
            Name = filter.Name,
            CriteriaJson = filter.CriteriaJson,
            SharingScope = filter.SharingScope,
            IsMine = filter.UserId == userId
        }).ToList();
    }

    public async Task<ServiceResult<int>> CreateAsync(
        string userId,
        SavedFilterFormDto form)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return ServiceResult<int>.Fail("User is not authenticated.");

        var validation = await ValidateAsync(userId, form);

        if (validation != null)
            return ServiceResult<int>.Fail(
                validation.Error!,
                validation.ErrorField);

        var name = form.Name.Trim();

        if (await _filters.NameExistsAsync(
            userId,
            form.ProjectId,
            name))
        {
            return ServiceResult<int>.Fail(
                "You already have a filter with this name.",
                "Name");
        }

        var filter = new SavedFilter
        {
            UserId = userId,
            ProjectId = form.ProjectId,
            Name = name,
            CriteriaJson = form.CriteriaJson.Trim(),
            SharingScope = form.SharingScope
        };

        await _filters.AddAsync(filter);
        await _uow.SaveChangesAsync();

        return ServiceResult<int>.Ok(filter.Id);
    }

    public async Task<ServiceResult> UpdateAsync(
        string userId,
        int filterId,
        SavedFilterFormDto form)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return ServiceResult.Fail("User is not authenticated.");

        var filter = await _filters.GetByIdAsync(filterId);

        if (filter == null || filter.UserId != userId)
            return ServiceResult.Fail("Filter not found.");

        var validation = await ValidateAsync(userId, form);

        if (validation != null)
            return validation;

        var name = form.Name.Trim();

        if (await _filters.NameExistsAsync(
            userId,
            form.ProjectId,
            name,
            filterId))
        {
            return ServiceResult.Fail(
                "You already have a filter with this name.",
                "Name");
        }

        filter.ProjectId = form.ProjectId;
        filter.Name = name;
        filter.CriteriaJson = form.CriteriaJson.Trim();
        filter.SharingScope = form.SharingScope;

        _filters.Update(filter);
        await _uow.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(
        string userId,
        int filterId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return ServiceResult.Fail("User is not authenticated.");

        var filter = await _filters.GetByIdAsync(filterId);

        if (filter == null || filter.UserId != userId)
            return ServiceResult.Fail("Filter not found.");

        _filters.Remove(filter);
        await _uow.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    // Apply a saved filter and return matching tasks.
    public async Task<IReadOnlyList<GlobalSearchDto>> ApplyAsync(
        string userId,
        int filterId)
    {
        if (string.IsNullOrWhiteSpace(userId) || filterId <= 0)
            return new List<GlobalSearchDto>();

        var filter = await _filters.GetByIdAsync(filterId);

        if (filter == null)
            return new List<GlobalSearchDto>();

        // Private filters can only be used by their owner.
        if (filter.ProjectId == null && filter.UserId != userId)
            return new List<GlobalSearchDto>();

        // Verify project access for project filters.
        if (filter.ProjectId.HasValue)
        {
            var project = await _projects.GetByIdAsync(
                filter.ProjectId.Value);

            if (project == null || project.IsArchived)
                return new List<GlobalSearchDto>();

            var canView = await _permissions.HasPermissionAsync(
                userId,
                PermissionNames.ProjectView,
                workspaceId: project.WorkspaceId);

            if (!canView)
                return new List<GlobalSearchDto>();

            // A filter owned by another user must be shared.
            if (filter.UserId != userId &&
                filter.SharingScope != FilterSharingScopes.Project)
            {
                return new List<GlobalSearchDto>();
            }
        }

        SavedFilterCriteriaDto criteria;

        try
        {
            criteria = JsonSerializer.Deserialize<SavedFilterCriteriaDto>(
                filter.CriteriaJson,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                }) ?? new SavedFilterCriteriaDto();
        }
        catch (JsonException)
        {
            return new List<GlobalSearchDto>();
        }

        var query = _tasks.Query(asNoTracking: true)
            .Where(task => !task.IsArchived);

        if (filter.ProjectId.HasValue)
        {
            var projectId = filter.ProjectId.Value;

            query = query.Where(task =>
                task.Column.Board.ProjectId == projectId);
        }
        else
        {
            // Global private filters search only accessible projects.
            var projects = await _projects.GetAllAsync();
            var accessibleProjectIds = new List<int>();

            foreach (var project in projects)
            {
                if (project.IsArchived)
                    continue;

                var canView = await _permissions.HasPermissionAsync(
                    userId,
                    PermissionNames.ProjectView,
                    workspaceId: project.WorkspaceId);

                if (canView)
                    accessibleProjectIds.Add(project.Id);
            }

            query = query.Where(task =>
                accessibleProjectIds.Contains(
                    task.Column.Board.ProjectId));
        }

        if (!string.IsNullOrWhiteSpace(criteria.Keyword))
        {
            var keyword = criteria.Keyword.Trim();

            query = query.Where(task =>
                task.Title.Contains(keyword) ||
                (task.Description != null &&
                 task.Description.Contains(keyword)));
        }

        if (!string.IsNullOrWhiteSpace(criteria.Priority))
        {
            var priority = criteria.Priority.Trim();

            query = query.Where(task =>
                task.Priority == priority);
        }

        if (!string.IsNullOrWhiteSpace(criteria.Status))
        {
            var status = criteria.Status.Trim();

            query = query.Where(task =>
                task.Column.Name == status);
        }

        if (criteria.AssignedToMe)
        {
            query = query.Where(task =>
                task.Assignees.Any(assignee =>
                    assignee.UserId == userId));
        }

        if (criteria.OverdueOnly)
        {
            var now = DateTime.UtcNow;

            query = query.Where(task =>
                task.DueDate.HasValue &&
                task.DueDate.Value < now &&
                task.CompletedAt == null &&
                !task.Column.IsCompletionColumn);
        }

        return await query
            .OrderByDescending(task => task.CreatedAt)
            .Take(100)
            .Select(task => new GlobalSearchDto
            {
                TaskId = task.Id,
                Title = task.Title,
                Description = task.Description,
                Priority = task.Priority,
                DueDate = task.DueDate,
                ColumnName = task.Column.Name,
                BoardName = task.Column.Board.Name,
                ProjectId = task.Column.Board.ProjectId,
                ProjectName = task.Column.Board.Project.Name
            })
            .ToListAsync();
    }

    // Validation helpers.
    private async Task<ServiceResult?> ValidateAsync(
        string userId,
        SavedFilterFormDto form)
    {
        if (form == null)
            return ServiceResult.Fail("Invalid filter data.");

        var name = (form.Name ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(name))
            return ServiceResult.Fail(
                "Filter name is required.",
                "Name");

        if (name.Length > 100)
            return ServiceResult.Fail(
                "Name can be up to 100 characters.",
                "Name");

        if (!FilterSharingScopes.All.Contains(form.SharingScope))
            return ServiceResult.Fail(
                "Invalid sharing option.",
                "SharingScope");

        if (form.ProjectId.HasValue && form.ProjectId.Value <= 0)
            return ServiceResult.Fail(
                "Invalid project.",
                "ProjectId");

        if (form.SharingScope == FilterSharingScopes.Project &&
            !form.ProjectId.HasValue)
        {
            return ServiceResult.Fail(
                "Choose a project to share this filter with.",
                "ProjectId");
        }

        if (string.IsNullOrWhiteSpace(form.CriteriaJson))
            return ServiceResult.Fail(
                "Filter criteria are required.",
                "CriteriaJson");

        try
        {
            using var document = JsonDocument.Parse(form.CriteriaJson);

            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return ServiceResult.Fail(
                    "Filter criteria must be a JSON object.",
                    "CriteriaJson");
            }
        }
        catch (JsonException)
        {
            return ServiceResult.Fail(
                "Filter criteria are not valid JSON.",
                "CriteriaJson");
        }

        if (form.ProjectId.HasValue &&
            !await CanViewProjectAsync(userId, form.ProjectId.Value))
        {
            return ServiceResult.Fail(
                "Project not found or you do not have access to it.",
                "ProjectId");
        }

        return null;
    }

    private async Task<bool> CanViewProjectAsync(
        string userId,
        int projectId)
    {
        var project = await _projects.GetByIdAsync(projectId);

        if (project == null || project.IsArchived)
            return false;

        return await _permissions.HasPermissionAsync(
            userId,
            PermissionNames.ProjectView,
            workspaceId: project.WorkspaceId);
    }
}
