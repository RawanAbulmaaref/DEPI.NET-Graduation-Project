using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class TaskTemplateChecklistItemRepository : GenericRepository<TaskTemplateChecklistItem>, ITaskTemplateChecklistItemRepository
{
    public TaskTemplateChecklistItemRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<TaskTemplateChecklistItem>> GetByTemplateAsync(int templateId)
        => await _set.AsNoTracking()
            .Where(i => i.TaskTemplateId == templateId)
            .OrderBy(i => i.Position)
            .ToListAsync();

    public async Task<int> GetNextPositionAsync(int templateId)
        => (await _set.Where(i => i.TaskTemplateId == templateId).MaxAsync(i => (int?)i.Position) ?? -1) + 1;

    public async Task RemoveAllByTemplateAsync(int templateId)
    {
        var items = await _set.Where(i => i.TaskTemplateId == templateId).ToListAsync();
        _set.RemoveRange(items);
    }
}