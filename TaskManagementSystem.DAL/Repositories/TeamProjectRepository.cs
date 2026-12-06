using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class TeamProjectRepository : GenericRepository<TeamProject>, ITeamProjectRepository
{
    public TeamProjectRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<TeamProject>> GetByTeamAsync(int teamId)
        => await _set.AsNoTracking()
            .Include(tp => tp.Project)
            .Where(tp => tp.TeamId == teamId)
            .ToListAsync();

    public async Task<IReadOnlyList<TeamProject>> GetByProjectAsync(int projectId)
        => await _set.AsNoTracking()
            .Include(tp => tp.Team)
            .Where(tp => tp.ProjectId == projectId)
            .ToListAsync();

    public async Task<bool> ExistsAsync(int teamId, int projectId)
        => await _set.AnyAsync(tp => tp.TeamId == teamId && tp.ProjectId == projectId);

    public async Task RemoveAllByProjectAsync(int projectId)
    {
        var items = await _set.Where(tp => tp.ProjectId == projectId).ToListAsync();
        _set.RemoveRange(items);
    }
}
