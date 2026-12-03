using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class SprintRepository : GenericRepository<Sprint>, ISprintRepository
{
    public SprintRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<Sprint>> GetByProjectAsync(int projectId)
        => await _set.AsNoTracking()
            .Where(s => s.ProjectId == projectId)
            .OrderBy(s => s.StartDate)
            .ToListAsync();

    public async Task<Sprint?> GetCurrentAsync(int projectId, DateOnly today)
        => await _set.AsNoTracking()
            .FirstOrDefaultAsync(s => s.ProjectId == projectId && s.StartDate <= today && s.EndDate >= today);

    public async Task<IReadOnlyList<Sprint>> GetUpcomingAsync(int projectId, DateOnly today)
        => await _set.AsNoTracking()
            .Where(s => s.ProjectId == projectId && s.StartDate > today)
            .OrderBy(s => s.StartDate)
            .ToListAsync();

    public async Task<IReadOnlyList<Sprint>> GetPastAsync(int projectId, DateOnly today)
        => await _set.AsNoTracking()
            .Where(s => s.ProjectId == projectId && s.EndDate < today)
            .OrderByDescending(s => s.EndDate)
            .ToListAsync();

    public async Task<bool> HasOverlapAsync(int projectId, DateOnly start, DateOnly end, int? excludeSprintId = null)
        => await _set.AnyAsync(s => s.ProjectId == projectId
                                      && (excludeSprintId == null || s.Id != excludeSprintId)
                                      && s.StartDate <= end && s.EndDate >= start);
}
