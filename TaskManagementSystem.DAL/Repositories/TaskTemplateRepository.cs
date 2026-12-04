using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class TaskTemplateRepository : GenericRepository<TaskTemplate>, ITaskTemplateRepository
{
    public TaskTemplateRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<TaskTemplate>> GetByProjectAsync(int projectId)
        => await _set.AsNoTracking()
            .Where(t => t.ProjectId == projectId)
            .OrderBy(t => t.Name)
            .ToListAsync();

    public async Task<TaskTemplate?> GetWithChecklistAsync(int templateId)
        => await _set
            .Include(t => t.ChecklistItems.OrderBy(i => i.Position))
            .FirstOrDefaultAsync(t => t.Id == templateId);

    public async Task<bool> NameExistsInProjectAsync(int projectId, string name, int? excludeTemplateId = null)
        => await _set.AnyAsync(t => t.ProjectId == projectId
                                    && t.Name == name
                                    && (excludeTemplateId == null || t.Id != excludeTemplateId));
}