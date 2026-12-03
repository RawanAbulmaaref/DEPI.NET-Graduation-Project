using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class TeamMembershipRepository : GenericRepository<TeamMembership>, ITeamMembershipRepository
{
    public TeamMembershipRepository(AppDbContext context) : base(context) { }

    public async Task<TeamMembership?> GetByTeamAndUserAsync(int teamId, string userId)
        => await _set.Include(m => m.Role)
                       .FirstOrDefaultAsync(m => m.TeamId == teamId && m.UserId == userId);

    public async Task<IReadOnlyList<TeamMembership>> GetByTeamAsync(int teamId)
        => await _set.AsNoTracking()
            .Include(m => m.User)
            .Include(m => m.Role)
            .Where(m => m.TeamId == teamId)
            .OrderBy(m => m.JoinedAt)
            .ToListAsync();

    public async Task<IReadOnlyList<TeamMembership>> GetByUserAsync(string userId)
        => await _set.AsNoTracking()
            .Include(m => m.Team)
            .Include(m => m.Role)
            .Where(m => m.UserId == userId)
            .ToListAsync();

    public async Task<IReadOnlyList<TeamMembership>> GetByTeamAndRoleAsync(int teamId, int roleId)
        => await _set.AsNoTracking()
            .Include(m => m.User)
            .Where(m => m.TeamId == teamId && m.RoleId == roleId)
            .ToListAsync();

    public async Task<bool> IsMemberAsync(int teamId, string userId)
        => await _set.AnyAsync(m => m.TeamId == teamId && m.UserId == userId);

    public async Task<int> CountByTeamAsync(int teamId)
        => await _set.CountAsync(m => m.TeamId == teamId);
}
