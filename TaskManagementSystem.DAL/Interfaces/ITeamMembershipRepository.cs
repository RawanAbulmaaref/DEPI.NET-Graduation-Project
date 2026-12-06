using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface ITeamMembershipRepository : IGenericRepository<TeamMembership>
{
    // Unique index (TeamId, UserId). Tracked entity, so it can be updated directly.
    Task<TeamMembership?> GetByTeamAndUserAsync(int teamId, string userId);

    // Includes User + Role
    Task<IReadOnlyList<TeamMembership>> GetByTeamAsync(int teamId);

    // Includes Team + Role
    Task<IReadOnlyList<TeamMembership>> GetByUserAsync(string userId);

    Task<IReadOnlyList<TeamMembership>> GetByTeamAndRoleAsync(int teamId, int roleId);
    Task<bool> IsMemberAsync(int teamId, string userId);
    Task<int> CountByTeamAsync(int teamId);
}
