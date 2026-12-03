using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class ProjectTemplateColumnRepository : GenericRepository<ProjectTemplateColumn>, IProjectTemplateColumnRepository
{
    public ProjectTemplateColumnRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<ProjectTemplateColumn>> GetByTemplateAsync(int templateId)
        => await _set.AsNoTracking()
            .Where(c => c.TemplateId == templateId)
            .OrderBy(c => c.Position)
            .ToListAsync();

    public async Task<int> GetMaxPositionAsync(int templateId)
        => await _set.Where(c => c.TemplateId == templateId).MaxAsync(c => (int?)c.Position) ?? 0;

    public async Task<bool> NameExistsInTemplateAsync(int templateId, string name, int? excludeColumnId = null)
        => await _set.AnyAsync(c => c.TemplateId == templateId
                                      && c.Name == name
                                      && (excludeColumnId == null || c.Id != excludeColumnId));
}
