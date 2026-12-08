using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class TaskAssigneeRepository : GenericRepository<TaskAssignee>, ITaskAssigneeRepository
{
    public TaskAssigneeRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<TaskAssignee>> GetByTaskAsync(int taskId)
        => await _set.AsNoTracking()
            .Include(a => a.User)
            .Where(a => a.TaskId == taskId)
            .ToListAsync();

    public async Task<IReadOnlyList<TaskAssignee>> GetByUserAsync(string userId)
        => await _set.AsNoTracking()
            .Include(a => a.Task)
            .Where(a => a.UserId == userId && !a.Task.IsArchived)
            .ToListAsync();

    public async Task<bool> ExistsAsync(int taskId, string userId)
        => await _set.AnyAsync(a => a.TaskId == taskId && a.UserId == userId);

    public async Task RemoveAllByTaskAsync(int taskId)
    {
        var items = await _set.Where(a => a.TaskId == taskId).ToListAsync();
        _set.RemoveRange(items);
    }
}