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
    private readonly IPermissionChecker _permissions;
    private readonly IUnitOfWork _uow;

    public SavedFilterService(ISavedFilterRepository filters,
                              IProjectRepository projects,
                              IPermissionChecker permissions,
                              IUnitOfWork uow)
    {
        _filters = filters;
        _projects = projects;
        _permissions = permissions;
        _uow = uow;
    }

    public async Task<IReadOnlyList<SavedFilterDto>> GetVisibleAsync(string userId, int? projectId)
    {
        IReadOnlyList<SavedFilter> items;

        if (projectId.HasValue)
        {
            if (!await CanViewProjectAsync(userId, projectId.Value))
                return new List<SavedFilterDto>();
            items = await _filters.GetVisibleAsync(userId, projectId, FilterSharingScopes.Project);
        }
        else
        {
            items = await _filters.GetByUserAsync(userId);
        }

        return items.Select(f => new SavedFilterDto
        {
            Id = f.Id,
            ProjectId = f.ProjectId,
            Name = f.Name,
            CriteriaJson = f.CriteriaJson,
            SharingScope = f.SharingScope,
            IsMine = f.UserId == userId
        }).ToList();
    }

    public async Task<ServiceResult<int>> CreateAsync(string userId, SavedFilterFormDto form)
    {
        var error = await ValidateAsync(userId, form);
        if (error != null) return ServiceResult<int>.Fail(error.Error!, error.ErrorField);

        var name = form.Name.Trim();
        if (await _filters.NameExistsAsync(userId, form.ProjectId, name))
            return ServiceResult<int>.Fail("You already have a filter with this name.", "Name");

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

    public async Task<ServiceResult> UpdateAsync(string userId, int filterId, SavedFilterFormDto form)
    {
        var filter = await _filters.GetByIdAsync(filterId);
        if (filter == null || filter.UserId != userId)
            return ServiceResult.Fail("Filter not found.");

        var error = await ValidateAsync(userId, form);
        if (error != null) return error;

        var name = form.Name.Trim();
        if (await _filters.NameExistsAsync(userId, form.ProjectId, name, filterId))
            return ServiceResult.Fail("You already have a filter with this name.", "Name");

        filter.ProjectId = form.ProjectId;
        filter.Name = name;
        filter.CriteriaJson = form.CriteriaJson.Trim();
        filter.SharingScope = form.SharingScope;

        _filters.Update(filter);
        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(string userId, int filterId)
    {
        var filter = await _filters.GetByIdAsync(filterId);
        if (filter == null || filter.UserId != userId)
            return ServiceResult.Fail("Filter not found.");

        _filters.Remove(filter);
        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    // ---------- helpers ----------

    private async Task<ServiceResult?> ValidateAsync(string userId, SavedFilterFormDto form)
    {
        var name = (form.Name ?? string.Empty).Trim();
        if (name.Length == 0) return ServiceResult.Fail("Filter name is required.", "Name");
        if (name.Length > 100) return ServiceResult.Fail("Name can be up to 100 characters.", "Name");

        if (!FilterSharingScopes.All.Contains(form.SharingScope))
            return ServiceResult.Fail("Invalid sharing option.", "SharingScope");

        if (form.SharingScope == FilterSharingScopes.Project && !form.ProjectId.HasValue)
            return ServiceResult.Fail("Choose a project to share this filter with.", "ProjectId");

        if (string.IsNullOrWhiteSpace(form.CriteriaJson))
            return ServiceResult.Fail("Filter criteria are required.", "CriteriaJson");
        try
        {
            using var _ = JsonDocument.Parse(form.CriteriaJson);
        }
        catch (JsonException)
        {
            return ServiceResult.Fail("Filter criteria are not valid JSON.", "CriteriaJson");
        }

        if (form.ProjectId.HasValue && !await CanViewProjectAsync(userId, form.ProjectId.Value))
            return ServiceResult.Fail("Project not found.", "ProjectId");

        return null;
    }

    private async Task<bool> CanViewProjectAsync(string userId, int projectId)
    {
        var project = await _projects.GetByIdAsync(projectId);
        if (project == null) return false;
        return await _permissions.HasPermissionAsync(userId, PermissionNames.ProjectView,
                                                     workspaceId: project.WorkspaceId);
    }
}
