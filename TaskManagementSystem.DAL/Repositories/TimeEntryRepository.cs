using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class TimeEntryRepository : GenericRepository<TimeEntry>, ITimeEntryRepository
{
    public TimeEntryRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<TimeEntry>> GetByUserAsync(string userId, DateTime fromUtc, DateTime toUtc)
        => await _set.AsNoTracking()
            .Include(e => e.Task).ThenInclude(t => t.Column).ThenInclude(c => c.Board).ThenInclude(b => b.Project)
            .Include(e => e.User)
            .Where(e => e.UserId == userId && e.StartedAt >= fromUtc && e.StartedAt < toUtc)
            .OrderByDescending(e => e.StartedAt)
            .ToListAsync();

    public async Task<TimeEntry?> GetRunningAsync(string userId)
        => await _set
            .Include(e => e.Task)
            .Where(e => e.UserId == userId && e.EndedAt == null)
            .OrderByDescending(e => e.StartedAt)
            .FirstOrDefaultAsync();

    public async Task<IReadOnlyList<TimeEntry>> GetByTaskAsync(int taskId)
        => await _set.AsNoTracking()
            .Include(e => e.Task).ThenInclude(t => t.Column).ThenInclude(c => c.Board).ThenInclude(b => b.Project)
            .Include(e => e.User)
            .Where(e => e.TaskId == taskId)
            .OrderByDescending(e => e.StartedAt)
            .ToListAsync();

    public async Task<IReadOnlyList<TimeEntry>> GetByTasksAsync(IEnumerable<int> taskIds)
    {
        var ids = taskIds.Distinct().ToList();
        if (ids.Count == 0)
            return Array.Empty<TimeEntry>();

        return await _set.AsNoTracking()
            .Where(e => ids.Contains(e.TaskId))
            .ToListAsync();
    }
}
