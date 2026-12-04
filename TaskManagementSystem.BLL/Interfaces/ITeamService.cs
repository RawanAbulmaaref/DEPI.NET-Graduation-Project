using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Interfaces;

public interface ITeamService
{
    // Workspace owner sees every team; everyone else sees only the teams they belong to
    Task<IReadOnlyList<TeamListItemDto>> GetTeamsAsync(int workspaceId, string userId);

    // Null when the team does not exist or the user is neither a member nor the workspace owner
    Task<TeamDetailsDto?> GetDetailsAsync(int teamId, string userId);

    Task<IReadOnlyList<TeamMemberDto>> GetMembersAsync(int teamId);

    // All roles, strongest first
    Task<IReadOnlyList<TeamRoleDto>> GetRolesAsync();

    // The creator becomes the team's Owner
    Task<ServiceResult<int>> CreateAsync(int workspaceId, string userId, CreateTeamDto dto);
    Task<ServiceResult> UpdateAsync(int teamId, UpdateTeamDto dto);

    // Hierarchy rules: you can't give or change a role stronger than your own, and not your own role
    Task<ServiceResult> ChangeMemberRoleAsync(int teamId, string actorId, string targetUserId, int newRoleId);
    Task<ServiceResult> RemoveMemberAsync(int teamId, string actorId, string targetUserId);

    // Distinct people across all teams of the workspace, plus the owner. Null when the user has no access.
    Task<IReadOnlyList<WorkspaceMemberDto>?> GetWorkspaceMembersAsync(int workspaceId, string userId);
}
