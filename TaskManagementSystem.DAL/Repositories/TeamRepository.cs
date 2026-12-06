using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class TeamRepository : GenericRepository<Team>, ITeamRepository
{
    public TeamRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<Team>> GetByWorkspaceAsync(int workspaceId)
        => await _set.AsNoTracking()
            .Where(t => t.WorkspaceId == workspaceId)
            .OrderBy(t => t.Name)
            .ToListAsync();

    public async Task<IReadOnlyList<Team>> GetByUserAsync(string userId)
        => await _set.AsNoTracking()
            .Where(t => t.Memberships.Any(m => m.UserId == userId))
            .OrderBy(t => t.Name)
            .ToListAsync();

    public async Task<Team?> GetWithMembersAsync(int teamId)
        => await _set
            .Include(t => t.Memberships).ThenInclude(m => m.User)
            .Include(t => t.Memberships).ThenInclude(m => m.Role)
            .AsSplitQuery()
            .FirstOrDefaultAsync(t => t.Id == teamId);

    public async Task<Team?> GetWithProjectsAsync(int teamId)
        => await _set
            .Include(t => t.TeamProjects).ThenInclude(tp => tp.Project)
            .FirstOrDefaultAsync(t => t.Id == teamId);

    public async Task<bool> NameExistsInWorkspaceAsync(int workspaceId, string name, int? excludeTeamId = null)
        => await _set.AnyAsync(t => t.WorkspaceId == workspaceId
                                      && t.Name == name
                                      && (excludeTeamId == null || t.Id != excludeTeamId));
}
