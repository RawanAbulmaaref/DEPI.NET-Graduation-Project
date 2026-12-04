using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.DAL.Seed;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class WorkspaceService : IWorkspaceService
{
    private readonly IWorkspaceRepository _workspaces;
    private readonly ITeamMembershipRepository _memberships;
    private readonly IUnitOfWork _uow;

    public WorkspaceService(IWorkspaceRepository workspaces,
                            ITeamMembershipRepository memberships,
                            IUnitOfWork uow)
    {
        _workspaces = workspaces;
        _memberships = memberships;
        _uow = uow;
    }

    public async Task<IReadOnlyList<WorkspaceListItemDto>> GetMyWorkspacesAsync(string userId)
    {
        var workspaces = await AccessibleTo(userId).OrderBy(w => w.Name).ToListAsync();
        var myMemberships = (await _memberships.GetByUserAsync(userId))
            .Where(m => m.Status == "Active")
            .ToList();

        var items = new List<WorkspaceListItemDto>();
        foreach (var w in workspaces)
        {
            var isOwner = w.OwnerId == userId;
            items.Add(new WorkspaceListItemDto
            {
                Id = w.Id,
                Name = w.Name,
                Description = w.Description,
                IsOwner = isOwner,
                RoleName = isOwner
                    ? RoleNames.Owner
                    : HighestRoleName(myMemberships.Where(m => m.Team.WorkspaceId == w.Id)),
                MemberCount = await CountMembersAsync(w.Id, w.OwnerId)
            });
        }

        return items;
    }

    public async Task<WorkspaceDetailsDto?> GetDetailsAsync(int workspaceId, string userId)
    {
        var workspace = await AccessibleTo(userId)
            .Include(w => w.Owner)
            .FirstOrDefaultAsync(w => w.Id == workspaceId);

        if (workspace == null) return null;

        var isOwner = workspace.OwnerId == userId;
        var fullName = $"{workspace.Owner.FirstName} {workspace.Owner.LastName}".Trim();

        return new WorkspaceDetailsDto
        {
            Id = workspace.Id,
            Name = workspace.Name,
            Description = workspace.Description,
            CreatedAt = workspace.CreatedAt,
            OwnerId = workspace.OwnerId,
            OwnerName = string.IsNullOrEmpty(fullName) ? (workspace.Owner.Email ?? "Owner") : fullName,
            OwnerEmail = workspace.Owner.Email ?? string.Empty,
            IsOwner = isOwner,
            RoleName = isOwner ? RoleNames.Owner : await GetRoleNameAsync(workspaceId, userId)
        };
    }

    public async Task<WorkspaceOverviewDto?> GetOverviewAsync(int workspaceId, string userId)
    {
        var details = await GetDetailsAsync(workspaceId, userId);
        if (details == null) return null;

        var projects = _uow.Repository<Project>().Query(asNoTracking: true)
            .Where(p => p.WorkspaceId == workspaceId);

        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        return new WorkspaceOverviewDto
        {
            Id = details.Id,
            Name = details.Name,
            Description = details.Description,
            RoleName = details.RoleName,
            IsOwner = details.IsOwner,

            ProjectCount = await projects.CountAsync(p => !p.IsArchived),
            ArchivedProjectCount = await projects.CountAsync(p => p.IsArchived),
            TeamCount = await _uow.Repository<Team>().Query(asNoTracking: true)
                .CountAsync(t => t.WorkspaceId == workspaceId),
            MemberCount = await CountMembersAsync(workspaceId, details.OwnerId),
            TasksCompletedThisMonth = await _uow.Repository<TaskItem>().Query(asNoTracking: true)
                .CountAsync(t => t.CompletedAt != null
                                 && t.CompletedAt >= monthStart
                                 && t.Column.Board.Project.WorkspaceId == workspaceId),

            ActiveProjects = await projects
                .Where(p => !p.IsArchived)
                .OrderByDescending(p => p.CreatedAt)
                .Take(5)
                .Select(p => new ProjectSummaryDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    TeamCount = p.TeamProjects.Count,
                    CreatedAt = p.CreatedAt
                })
                .ToListAsync()
        };
    }

    public async Task<ServiceResult<int>> CreateAsync(string userId, CreateWorkspaceDto dto)
    {
        var name = (dto.Name ?? string.Empty).Trim();
        if (name.Length == 0)
            return ServiceResult<int>.Fail("Workspace name is required.", "Name");

        if (await _workspaces.NameExistsForOwnerAsync(userId, name))
            return ServiceResult<int>.Fail("You already have a workspace with this name.", "Name");

        var workspace = new Workspace
        {
            OwnerId = userId,
            Name = name,
            Description = CleanOrNull(dto.Description)
        };

        await _workspaces.AddAsync(workspace);
        await _uow.SaveChangesAsync();

        return ServiceResult<int>.Ok(workspace.Id);
    }

    public async Task<ServiceResult> UpdateAsync(int workspaceId, UpdateWorkspaceDto dto)
    {
        var workspace = await _workspaces.GetByIdAsync(workspaceId);
        if (workspace == null)
            return ServiceResult.Fail("Workspace not found.");

        var name = (dto.Name ?? string.Empty).Trim();
        if (name.Length == 0)
            return ServiceResult.Fail("Workspace name is required.", "Name");

        if (await _workspaces.NameExistsForOwnerAsync(workspace.OwnerId, name, workspaceId))
            return ServiceResult.Fail("You already have a workspace with this name.", "Name");

        workspace.Name = name;
        workspace.Description = CleanOrNull(dto.Description);

        _workspaces.Update(workspace);
        await _uow.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    // ---------------------------------------------------------------- helpers

    // Workspaces the user owns, or belongs to through an ACTIVE team membership
    private IQueryable<Workspace> AccessibleTo(string userId)
        => _uow.Repository<Workspace>().Query(asNoTracking: true)
            .Where(w => w.OwnerId == userId
                        || w.Teams.Any(t => t.Memberships.Any(m => m.UserId == userId && m.Status == "Active")));

    // Distinct people in the workspace: everyone in its teams, plus the owner
    private async Task<int> CountMembersAsync(int workspaceId, string ownerId)
    {
        var userIds = await _uow.Repository<TeamMembership>().Query(asNoTracking: true)
            .Where(m => m.Team.WorkspaceId == workspaceId && m.Status == "Active")
            .Select(m => m.UserId)
            .Distinct()
            .ToListAsync();

        return userIds.Contains(ownerId) ? userIds.Count : userIds.Count + 1;
    }

    private async Task<string> GetRoleNameAsync(int workspaceId, string userId)
    {
        var memberships = await _uow.Repository<TeamMembership>().Query(asNoTracking: true)
            .Include(m => m.Role)
            .Where(m => m.UserId == userId && m.Team.WorkspaceId == workspaceId)
            .ToListAsync();

        return HighestRoleName(memberships);
    }

    // The user can be in several teams with different roles; show the strongest one
    private static string HighestRoleName(IEnumerable<TeamMembership> memberships)
        => memberships.Where(m => m.Status == "Active")
               .OrderByDescending(m => m.Role.HierarchyLevel)
               .Select(m => m.Role.Name)
               .FirstOrDefault() ?? RoleNames.Member;

    private static string? CleanOrNull(string? text)
        => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
