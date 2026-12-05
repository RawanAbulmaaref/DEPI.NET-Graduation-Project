
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.DAL.Seed;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class ProjectService : IProjectService
{
    private readonly IProjectRepository _projects;
    private readonly IProjectTemplateRepository _templates;
    private readonly IPermissionChecker _permissions;
    private readonly IUnitOfWork _uow;
    private readonly IBoardRepository _boards;

    public ProjectService(
        IProjectRepository projects,
        IProjectTemplateRepository templates,
        IPermissionChecker permissions,
        IUnitOfWork uow)
    {
        _projects = projects;
        _templates = templates;
        _permissions = permissions;
        _uow = uow;
    }

    public async Task<IReadOnlyList<ProjectDto>> GetByWorkspaceAsync(
        string userId,
        int workspaceId,
        bool includeArchived = false)
    {
        var allowed = await _permissions.HasPermissionAsync(
            userId,
            PermissionNames.ProjectView,
            workspaceId: workspaceId);

        if (!allowed)
            return new List<ProjectDto>();

        var projects = await _projects.GetByWorkspaceAsync(
            workspaceId,
            includeArchived);

        return projects.Select(ToDto).ToList();
    }

    public async Task<ProjectDto?> GetAsync(
        string userId,
        int projectId)
    {
        var project = await _projects.GetByIdAsync(projectId);

        if (project == null)
            return null;

        var allowed = await _permissions.HasPermissionAsync(
            userId,
            PermissionNames.ProjectView,
            workspaceId: project.WorkspaceId);

        if (!allowed)
            return null;

        return ToDto(project);
    }

    public async Task<ServiceResult<int>> CreateAsync(
        string userId,
        int workspaceId,
        ProjectFormDto form)
    {
        var allowed = await _permissions.HasPermissionAsync(
            userId,
            PermissionNames.ProjectCreate,
            workspaceId: workspaceId);

        if (!allowed)
            return ServiceResult<int>.Fail(
                "You do not have permission to create projects.");

        var validation = Validate(form);

        if (validation != null)
            return ServiceResult<int>.Fail(
                validation.Error!,
                validation.ErrorField);

        var name = form.Name.Trim();

        if (await _projects.NameExistsInWorkspaceAsync(
            workspaceId, name))
        {
            return ServiceResult<int>.Fail(
                "A project with this name already exists.",
                "Name");
        }

        var project = new Project
        {
            WorkspaceId = workspaceId,
            CreatedById = userId,
            Name = name,
            Description = Clean(form.Description),
            PlannedStartDate = form.PlannedStartDate,
            PlannedEndDate = form.PlannedEndDate,
            CreatedAt = DateTime.UtcNow,
            IsArchived = false
        };

        await _projects.AddAsync(project);
        await _uow.SaveChangesAsync();

        return ServiceResult<int>.Ok(project.Id);
    }

    public async Task<ServiceResult<int>> CreateFromTemplateAsync(
        string userId,
        CreateProjectFromTemplateDto form)
    {
        if (form == null)
            return ServiceResult<int>.Fail("Invalid project data.");

        if (form.WorkspaceId <= 0)
            return ServiceResult<int>.Fail("Invalid workspace.");

        var allowed = await _permissions.HasPermissionAsync(
            userId,
            PermissionNames.ProjectCreate,
            workspaceId: form.WorkspaceId);

        if (!allowed)
            return ServiceResult<int>.Fail(
                "You do not have permission to create projects.");

        var name = (form.Name ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(name))
            return ServiceResult<int>.Fail(
                "Project name is required.",
                "Name");

        if (name.Length > 200)
            return ServiceResult<int>.Fail(
                "Project name cannot exceed 200 characters.",
                "Name");

        if (form.Description?.Length > 2000)
            return ServiceResult<int>.Fail(
                "Description cannot exceed 2000 characters.",
                "Description");

        if (form.PlannedStartDate.HasValue &&
            form.PlannedEndDate.HasValue &&
            form.PlannedEndDate < form.PlannedStartDate)
        {
            return ServiceResult<int>.Fail(
                "End date cannot be earlier than start date.",
                "PlannedEndDate");
        }

        if (await _projects.NameExistsInWorkspaceAsync(
            form.WorkspaceId, name))
        {
            return ServiceResult<int>.Fail(
                "A project with this name already exists.",
                "Name");
        }

        var template = await _templates.GetWithColumnsAsync(
            form.TemplateId);

        if (template == null)
            return ServiceResult<int>.Fail("Template not found.");

        if (template.Columns == null || !template.Columns.Any())
            return ServiceResult<int>.Fail(
                "This template has no board columns.");

        var now = DateTime.UtcNow;

        var orderedColumns = template.Columns
            .OrderBy(c => c.Position)
            .ToList();

        var project = new Project
        {
            WorkspaceId = form.WorkspaceId,
            CreatedById = userId,
            TemplateId = template.Id,
            Name = name,
            Description = Clean(form.Description),
            PlannedStartDate = form.PlannedStartDate,
            PlannedEndDate = form.PlannedEndDate,
            CreatedAt = now,
            IsArchived = false,

            Boards = new List<Board>
            {
                new Board
                {
                    Name = "Main Board",
                    Description = $"Board created from {template.Name} template",
                    DisplayOrder = 0,
                    CreatedAt = now,

                    Columns = orderedColumns
    .Select(c => new BoardColumn
    {
        Name = c.Name,
        Position = c.Position,
        WipLimit = null,

        IsCompletionColumn =
            string.Equals(
                c.Name?.Trim(),
                "Done",
                StringComparison.OrdinalIgnoreCase)
            ||
            string.Equals(
                c.Name?.Trim(),
                "Completed",
                StringComparison.OrdinalIgnoreCase)
    })
    .ToList()
                }
            }
        };

        await _projects.AddAsync(project);
        await _uow.SaveChangesAsync();

        return ServiceResult<int>.Ok(project.Id);
    }

    public async Task<IReadOnlyList<ProjectTemplateDto>> GetTemplatesAsync(
        string userId,
        int workspaceId)
    {
        var allowed = await _permissions.HasPermissionAsync(
            userId,
            PermissionNames.ProjectCreate,
            workspaceId: workspaceId);

        if (!allowed)
            return new List<ProjectTemplateDto>();

        var templates = await _templates.GetAllWithColumnsAsync();

        return templates.Select(t => new ProjectTemplateDto
        {
            Id = t.Id,
            Name = t.Name,
            Description = t.Description,

            Columns = t.Columns
                .OrderBy(c => c.Position)
                .Select(c => new ProjectTemplateColumnDto
                {
                    Name = c.Name,
                    Position = c.Position
                })
                .ToList()
        }).ToList();
    }

    public async Task<ServiceResult> UpdateAsync(
        string userId,
        int projectId,
        ProjectFormDto form)
    {
        var project = await _projects.GetByIdAsync(projectId);

        if (project == null)
            return ServiceResult.Fail("Project not found.");

        var allowed = await _permissions.HasPermissionAsync(
            userId,
            PermissionNames.ProjectEdit,
            workspaceId: project.WorkspaceId);

        if (!allowed)
            return ServiceResult.Fail(
                "You do not have permission to edit this project.");

        if (project.IsArchived)
            return ServiceResult.Fail(
                "Archived projects cannot be edited.");

        var validation = Validate(form);

        if (validation != null)
            return validation;

        var name = form.Name.Trim();

        if (await _projects.NameExistsInWorkspaceAsync(
            project.WorkspaceId,
            name,
            projectId))
        {
            return ServiceResult.Fail(
                "A project with this name already exists.",
                "Name");
        }

        project.Name = name;
        project.Description = Clean(form.Description);
        project.PlannedStartDate = form.PlannedStartDate;
        project.PlannedEndDate = form.PlannedEndDate;

        _projects.Update(project);
        await _uow.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> ArchiveAsync(
        string userId,
        int projectId)
    {
        var project = await _projects.GetByIdAsync(projectId);

        if (project == null)
            return ServiceResult.Fail("Project not found.");

        var allowed = await _permissions.HasPermissionAsync(
            userId,
            PermissionNames.ProjectArchive,
            workspaceId: project.WorkspaceId);

        if (!allowed)
            return ServiceResult.Fail(
                "You do not have permission to archive this project.");

        if (project.IsArchived)
            return ServiceResult.Fail(
                "Project is already archived.");

        project.IsArchived = true;
        project.ArchivedAt = DateTime.UtcNow;

        _projects.Update(project);
        await _uow.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> RestoreAsync(
        string userId,
        int projectId)
    {
        var project = await _projects.GetByIdAsync(projectId);

        if (project == null)
            return ServiceResult.Fail("Project not found.");

        var allowed = await _permissions.HasPermissionAsync(
            userId,
            PermissionNames.ProjectArchive,
            workspaceId: project.WorkspaceId);

        if (!allowed)
            return ServiceResult.Fail(
                "You do not have permission to restore this project.");

        if (!project.IsArchived)
            return ServiceResult.Fail(
                "Project is not archived.");

        project.IsArchived = false;
        project.ArchivedAt = null;

        _projects.Update(project);
        await _uow.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    private static ServiceResult? Validate(ProjectFormDto form)
    {
        if (form == null)
            return ServiceResult.Fail("Invalid project data.");

        var name = (form.Name ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(name))
            return ServiceResult.Fail(
                "Project name is required.",
                "Name");

        if (name.Length > 200)
            return ServiceResult.Fail(
                "Project name cannot exceed 200 characters.",
                "Name");

        if (form.Description?.Length > 2000)
            return ServiceResult.Fail(
                "Description cannot exceed 2000 characters.",
                "Description");

        if (form.PlannedStartDate.HasValue &&
            form.PlannedEndDate.HasValue &&
            form.PlannedEndDate < form.PlannedStartDate)
        {
            return ServiceResult.Fail(
                "End date cannot be earlier than start date.",
                "PlannedEndDate");
        }

        return null;
    }

    private static string? Clean(string? value)
        => string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();

    private static ProjectDto ToDto(Project project)
    {
        return new ProjectDto
        {
            Id = project.Id,
            Name = project.Name,
            WorkspaceId = project.WorkspaceId,
            Description = project.Description,
            PlannedStartDate = project.PlannedStartDate,
            PlannedEndDate = project.PlannedEndDate,
            IsArchived = project.IsArchived,
            ArchivedAt = project.ArchivedAt,
            CreatedAt = project.CreatedAt
        };
    }
}
