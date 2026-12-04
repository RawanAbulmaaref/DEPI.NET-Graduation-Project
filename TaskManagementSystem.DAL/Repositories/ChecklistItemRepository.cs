using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class ChecklistItemRepository : GenericRepository<ChecklistItem>, IChecklistItemRepository
{
    public ChecklistItemRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<ChecklistItem>> GetByTaskAsync(int taskId)
        => await _set.AsNoTracking()
            .Where(i => i.TaskId == taskId)
            .OrderBy(i => i.Position)
            .ToListAsync();

    public async Task<int> GetNextPositionAsync(int taskId)
        => (await _set.Where(i => i.TaskId == taskId).MaxAsync(i => (int?)i.Position) ?? -1) + 1;

    public async Task<(int Total, int Done)> GetProgressAsync(int taskId)
    {
        var total = await _set.CountAsync(i => i.TaskId == taskId);
        var done = await _set.CountAsync(i => i.TaskId == taskId && i.IsCompleted);
        return (total, done);
    }

    public async Task<bool> AreAllCompletedAsync(int taskId)
    {
        var hasItems = await _set.AnyAsync(i => i.TaskId == taskId);
        if (!hasItems)
            return false;

        return !await _set.AnyAsync(i => i.TaskId == taskId && !i.IsCompleted);
    }
}