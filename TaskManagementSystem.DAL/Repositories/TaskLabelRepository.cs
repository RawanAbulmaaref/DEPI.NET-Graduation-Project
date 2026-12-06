using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class TaskLabelRepository : GenericRepository<TaskLabel>, ITaskLabelRepository
{
    public TaskLabelRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<TaskLabel>> GetByTaskAsync(int taskId)
        => await _set.AsNoTracking()
            .Include(l => l.Label)
            .Where(l => l.TaskId == taskId)
            .ToListAsync();

    public async Task<bool> ExistsAsync(int taskId, int labelId)
        => await _set.AnyAsync(l => l.TaskId == taskId && l.LabelId == labelId);

    public async Task<int> CountByLabelAsync(int labelId)
        => await _set.CountAsync(l => l.LabelId == labelId);

    public async Task RemoveAllByTaskAsync(int taskId)
    {
        var items = await _set.Where(l => l.TaskId == taskId).ToListAsync();
        _set.RemoveRange(items);
    }
}