using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.DAL.Seed;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class TeamService : ITeamService
{
    // The workspace owner outranks every team role
    private const int WorkspaceOwnerLevel = 100;

    private readonly ITeamRepository _teams;
    private readonly ITeamMembershipRepository _memberships;
    private readonly ITeamRoleRepository _roles;
    private readonly IUnitOfWork _uow;

    public TeamService(ITeamRepository teams,
                       ITeamMembershipRepository memberships,
                       ITeamRoleRepository roles,
                       IUnitOfWork uow)
    {
        _teams = teams;
        _memberships = memberships;
        _roles = roles;
        _uow = uow;
    }

    public async Task<IReadOnlyList<TeamListItemDto>> GetTeamsAsync(int workspaceId, string userId)
    {
        var ownerId = await GetWorkspaceOwnerIdAsync(workspaceId);
        if (ownerId == null) return new List<TeamListItemDto>();

        var query = _uow.Repository<Team>().Query(asNoTracking: true)
            .Where(t => t.WorkspaceId == workspaceId);

        if (ownerId != userId)
            query = query.Where(t => t.Memberships.Any(m => m.UserId == userId && m.Status == "Active"));

        return await query
            .OrderBy(t => t.Name)
            .Select(t => new TeamListItemDto
            {
                Id = t.Id,
                Name = t.Name,
                Description = t.Description,
                MemberCount = t.Memberships.Count(m => m.Status == "Active"),
                ProjectCount = t.TeamProjects.Count,
                MyRoleName = t.Memberships
                    .Where(m => m.UserId == userId && m.Status == "Active")
                    .Select(m => m.Role.Name)
                    .FirstOrDefault() ?? string.Empty
            })
            .ToListAsync();
    }

    public async Task<TeamDetailsDto?> GetDetailsAsync(int teamId, string userId)
    {
        var team = await _uow.Repository<Team>().Query(asNoTracking: true)
            .Include(t => t.Workspace)
            .FirstOrDefaultAsync(t => t.Id == teamId);
        if (team == null) return null;

        var isOwner = team.Workspace.OwnerId == userId;
        var myMembership = await _uow.Repository<TeamMembership>().Query(asNoTracking: true)
            .Include(m => m.Role)
            .FirstOrDefaultAsync(m => m.TeamId == teamId && m.UserId == userId && m.Status == "Active");

        if (!isOwner && myMembership == null) return null;

        return new TeamDetailsDto
        {
            Id = team.Id,
            WorkspaceId = team.WorkspaceId,
            Name = team.Name,
            Description = team.Description,
            CreatedAt = team.CreatedAt,
            IsWorkspaceOwner = isOwner,
            MyRoleName = myMembership?.Role.Name ?? (isOwner ? RoleNames.Owner : string.Empty),
            MemberCount = await _uow.Repository<TeamMembership>().Query(asNoTracking: true)
                .CountAsync(m => m.TeamId == teamId && m.Status == "Active"),
            ProjectCount = await _uow.Repository<TeamProject>().Query(asNoTracking: true)
                .CountAsync(tp => tp.TeamId == teamId)
        };
    }

    public async Task<IReadOnlyList<TeamMemberDto>> GetMembersAsync(int teamId)
    {
        var team = await _teams.GetByIdAsync(teamId);
        if (team == null) return new List<TeamMemberDto>();

        var ownerId = await GetWorkspaceOwnerIdAsync(team.WorkspaceId);
        var members = await _memberships.GetByTeamAsync(teamId);

        return members
            .OrderByDescending(m => m.Role.HierarchyLevel)
            .ThenBy(m => m.JoinedAt)
            .Select(m => new TeamMemberDto
            {
                UserId = m.UserId,
                FullName = FullName(m.User),
                Email = m.User.Email ?? string.Empty,
                RoleId = m.RoleId,
                RoleName = m.Role.Name,
                RoleLevel = m.Role.HierarchyLevel,
                Status = m.Status,
                JoinedAt = m.JoinedAt,
                IsWorkspaceOwner = m.UserId == ownerId
            })
            .ToList();
    }

    public async Task<IReadOnlyList<TeamRoleDto>> GetRolesAsync()
    {
        var roles = await _roles.GetAllOrderedByHierarchyAsync();
        return roles.Select(r => new TeamRoleDto
        {
            Id = r.Id,
            Name = r.Name,
            Level = r.HierarchyLevel,
            Description = r.Description
        }).ToList();
    }

    public async Task<ServiceResult<int>> CreateAsync(int workspaceId, string userId, CreateTeamDto dto)
    {
        var ownerId = await GetWorkspaceOwnerIdAsync(workspaceId);
        if (ownerId == null)
            return ServiceResult<int>.Fail("Workspace not found.");

        var name = (dto.Name ?? string.Empty).Trim();
        if (name.Length == 0)
            return ServiceResult<int>.Fail("Team name is required.", "Name");
        if (name.Length > 200)
            return ServiceResult<int>.Fail("Team name can be up to 200 characters.", "Name");

        if (await _teams.NameExistsInWorkspaceAsync(workspaceId, name))
            return ServiceResult<int>.Fail("A team with this name already exists in this workspace.", "Name");

        var ownerRole = await _roles.GetByNameAsync(RoleNames.Owner);
        if (ownerRole == null)
            return ServiceResult<int>.Fail("The Owner role is missing from the database. Run the seeder.");

        var team = new Team
        {
            WorkspaceId = workspaceId,
            Name = name,
            Description = CleanOrNull(dto.Description)
        };

        // The person who creates the team starts as its Owner
        team.Memberships.Add(new TeamMembership
        {
            UserId = userId,
            RoleId = ownerRole.Id,
            Status = "Active"
        });

        await _teams.AddAsync(team);
        await _uow.SaveChangesAsync();

        return ServiceResult<int>.Ok(team.Id);
    }

    public async Task<ServiceResult> UpdateAsync(int teamId, UpdateTeamDto dto)
    {
        var team = await _teams.GetByIdAsync(teamId);
        if (team == null) return ServiceResult.Fail("Team not found.");

        var name = (dto.Name ?? string.Empty).Trim();
        if (name.Length == 0)
            return ServiceResult.Fail("Team name is required.", "Name");
        if (name.Length > 200)
            return ServiceResult.Fail("Team name can be up to 200 characters.", "Name");

        if (await _teams.NameExistsInWorkspaceAsync(team.WorkspaceId, name, teamId))
            return ServiceResult.Fail("A team with this name already exists in this workspace.", "Name");

        team.Name = name;
        team.Description = CleanOrNull(dto.Description);

        _teams.Update(team);
        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> ChangeMemberRoleAsync(int teamId, string actorId, string targetUserId, int newRoleId)
    {
        var team = await _teams.GetByIdAsync(teamId);
        if (team == null) return ServiceResult.Fail("Team not found.");

        if (actorId == targetUserId)
            return ServiceResult.Fail("You can't change your own role.");

        var membership = await _memberships.GetByTeamAndUserAsync(teamId, targetUserId);
        if (membership == null) return ServiceResult.Fail("This person is not a member of the team.");

        var newRole = await _roles.GetByIdAsync(newRoleId);
        if (newRole == null) return ServiceResult.Fail("Role not found.");

        var actorLevel = await GetActorLevelAsync(team, actorId);
        if (actorLevel <= membership.Role.HierarchyLevel)

            return ServiceResult.Fail("You can't change the role of someone who has a higher role than yours.");
        if (actorLevel <= newRole.HierarchyLevel)
            return ServiceResult.Fail("You can't give a role higher than your own.");

        membership.RoleId = newRole.Id;
        _memberships.Update(membership);
        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> RemoveMemberAsync(int teamId, string actorId, string targetUserId)
    {
        var team = await _teams.GetByIdAsync(teamId);
        if (team == null) return ServiceResult.Fail("Team not found.");

        if (actorId == targetUserId)
            return ServiceResult.Fail("You can't remove yourself from the team.");

        var membership = await _memberships.GetByTeamAndUserAsync(teamId, targetUserId);
        if (membership == null) return ServiceResult.Fail("This person is not a member of the team.");

        var actorLevel = await GetActorLevelAsync(team, actorId);
        if (actorLevel <= membership.Role.HierarchyLevel)
            return ServiceResult.Fail("You can't remove someone who has a higher role than yours.");

        _memberships.Remove(membership);
        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<IReadOnlyList<WorkspaceMemberDto>?> GetWorkspaceMembersAsync(int workspaceId, string userId)
    {
        var workspace = await _uow.Repository<Workspace>().Query(asNoTracking: true)
            .Include(w => w.Owner)
            .FirstOrDefaultAsync(w => w.Id == workspaceId);
        if (workspace == null) return null;

        var memberships = await _uow.Repository<TeamMembership>().Query(asNoTracking: true)
            .Include(m => m.User)
            .Include(m => m.Role)
            .Include(m => m.Team)
            .Where(m => m.Team.WorkspaceId == workspaceId && m.Status == "Active")
            .ToListAsync();

        var hasAccess = workspace.OwnerId == userId || memberships.Any(m => m.UserId == userId);
        if (!hasAccess) return null;

        var result = memberships
            .GroupBy(m => m.UserId)
            .Select(g =>
            {
                var user = g.First().User;
                var isOwner = g.Key == workspace.OwnerId;
                return new WorkspaceMemberDto
                {
                    UserId = g.Key,
                    FullName = FullName(user),
                    Email = user.Email ?? string.Empty,
                    IsOwner = isOwner,
                    RoleName = isOwner
                        ? RoleNames.Owner
                        : g.OrderByDescending(m => m.Role.HierarchyLevel).First().Role.Name,
                    Teams = g.Select(m => m.Team.Name).OrderBy(n => n).ToList()
                };
            })
            .ToList();

        // The owner belongs to the workspace even when they are not in any team
        if (result.All(r => r.UserId != workspace.OwnerId))
        {
            result.Add(new WorkspaceMemberDto
            {
                UserId = workspace.OwnerId,
                FullName = FullName(workspace.Owner),
                Email = workspace.Owner.Email ?? string.Empty,
                IsOwner = true,
                RoleName = RoleNames.Owner
            });
        }

        return result
            .OrderByDescending(r => r.IsOwner)
            .ThenBy(r => r.FullName)
            .ToList();
    }

    // ---------------------------------------------------------------- helpers

    private async Task<string?> GetWorkspaceOwnerIdAsync(int workspaceId)
        => await _uow.Repository<Workspace>().Query(asNoTracking: true)
            .Where(w => w.Id == workspaceId)
            .Select(w => w.OwnerId)
            .FirstOrDefaultAsync();

    // How strong the actor is inside this team: workspace owner > team role level > nothing
    private async Task<int> GetActorLevelAsync(Team team, string actorId)
    {
        var ownerId = await GetWorkspaceOwnerIdAsync(team.WorkspaceId);
        if (ownerId == actorId) return WorkspaceOwnerLevel;

        var membership = await _memberships.GetByTeamAndUserAsync(team.Id, actorId);
        return membership != null && membership.Status == "Active" ? membership.Role.HierarchyLevel : 0;
    }

    private static string FullName(ApplicationUser user)
    {
        var name = $"{user.FirstName} {user.LastName}".Trim();
        return string.IsNullOrEmpty(name) ? (user.Email ?? "User") : name;
    }

    private static string? CleanOrNull(string? text)
        => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
