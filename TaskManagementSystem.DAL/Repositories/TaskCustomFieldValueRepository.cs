using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class TaskCustomFieldValueRepository : GenericRepository<TaskCustomFieldValue>, ITaskCustomFieldValueRepository
{
    public TaskCustomFieldValueRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<TaskCustomFieldValue>> GetByTaskAsync(int taskId)
        => await _set.AsNoTracking()
            .Include(v => v.CustomField)
            .Where(v => v.TaskId == taskId)
            .ToListAsync();

    public async Task<int> CountByFieldAsync(int customFieldId)
        => await _set.CountAsync(v => v.CustomFieldId == customFieldId);

    public async Task RemoveAllByTaskAsync(int taskId)
    {
        var items = await _set.Where(v => v.TaskId == taskId).ToListAsync();
        _set.RemoveRange(items);
    }
}