using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Seed;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class PermissionChecker : IPermissionChecker
{
    // Permissions that belong to the person who owns the workspace itself.
    // Being "Owner" of a team makes you a co-owner of that team, not of the workspace,
    // so a team role must never hand these out.
    private static readonly HashSet<string> WorkspaceOwnerOnly =
        new(StringComparer.OrdinalIgnoreCase)
        {
            PermissionNames.WorkspaceManage
        };

    private readonly ITeamRepository _teams;
    private readonly ITeamMembershipRepository _memberships;
    private readonly IRolePermissionRepository _rolePermissions;
    private readonly IWorkspaceRepository _workspaces;

    public PermissionChecker(ITeamRepository teams,
                             ITeamMembershipRepository memberships,
                             IRolePermissionRepository rolePermissions,
                             IWorkspaceRepository workspaces)
    {
        _teams = teams;
        _memberships = memberships;
        _rolePermissions = rolePermissions;
        _workspaces = workspaces;
    }

    public async Task<bool> HasPermissionAsync(string userId, string permissionName,
                                               int? teamId = null, int? workspaceId = null)
    {
        if (string.IsNullOrEmpty(userId)) return false;

        // Workspace settings belong to the workspace owner and nobody else.
        // Checked first, so no team role and no co-owner can get past it.
        if (WorkspaceOwnerOnly.Contains(permissionName))
        {
            if (!workspaceId.HasValue) return false;

            return await IsWorkspaceOwnerAsync(workspaceId.Value, userId);
        }

        // 1) inside one team
        if (teamId.HasValue)
        {
            var team = await _teams.GetByIdAsync(teamId.Value);
            if (team == null) return false;
            if (await IsWorkspaceOwnerAsync(team.WorkspaceId, userId)) return true;

            var membership = await _memberships.GetByTeamAndUserAsync(teamId.Value, userId);
            return membership is { Status: "Active" }
                   && await _rolePermissions.RoleHasPermissionAsync(membership.RoleId, permissionName);
        }

        // 2) inside one workspace (any of its teams)
        if (workspaceId.HasValue)
        {
            if (await IsWorkspaceOwnerAsync(workspaceId.Value, userId)) return true;

            var inWorkspace = (await _memberships.GetByUserAsync(userId))
                .Where(m => m.Status == "Active" && m.Team.WorkspaceId == workspaceId.Value);
            return await AnyRoleHasPermissionAsync(inWorkspace, permissionName);
        }

        // 3) no context (list pages): owner of any workspace, or any team role with the permission
        if ((await _workspaces.GetByOwnerAsync(userId)).Count > 0) return true;

        var all = (await _memberships.GetByUserAsync(userId)).Where(m => m.Status == "Active");
        return await AnyRoleHasPermissionAsync(all, permissionName);
    }

    private async Task<bool> IsWorkspaceOwnerAsync(int workspaceId, string userId)
    {
        var workspace = await _workspaces.GetByIdAsync(workspaceId);
        return workspace != null && workspace.OwnerId == userId;
    }

    private async Task<bool> AnyRoleHasPermissionAsync(IEnumerable<TeamMembership> memberships, string permissionName)
    {
        foreach (var roleId in memberships.Select(m => m.RoleId).Distinct())
        {
            if (await _rolePermissions.RoleHasPermissionAsync(roleId, permissionName))
                return true;
        }
        return false;
    }
}