
using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class ActivityLogEntryRepository
    : GenericRepository<ActivityLogEntry>, IActivityLogEntryRepository
{
    public ActivityLogEntryRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<ActivityLogEntry>> GetByTaskAsync(int taskId)
        => await _set
            .AsNoTracking()
            .Where(a => a.TaskId == taskId)
            .Include(a => a.User)
            .OrderByDescending(a => a.Timestamp)
            .ToListAsync();

    public async Task<IReadOnlyList<ActivityLogEntry>> GetByProjectAsync(int projectId)
        => await _set
            .AsNoTracking()
            .Where(a => a.ProjectId == projectId)
            .Include(a => a.User)
            .OrderByDescending(a => a.Timestamp)
            .ToListAsync();

    public async Task<IReadOnlyList<ActivityLogEntry>> GetByUserAsync(string userId)
        => await _set
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .Include(a => a.Task)
            .Include(a => a.Project)
            .OrderByDescending(a => a.Timestamp)
            .ToListAsync();

    public async Task<IReadOnlyList<ActivityLogEntry>> GetByDateRangeAsync(
        DateTime startDate,
        DateTime endDate)
        => await _set
            .AsNoTracking()
            .Where(a => a.Timestamp >= startDate && a.Timestamp <= endDate)
            .Include(a => a.User)
            .OrderByDescending(a => a.Timestamp)
            .ToListAsync();
}
