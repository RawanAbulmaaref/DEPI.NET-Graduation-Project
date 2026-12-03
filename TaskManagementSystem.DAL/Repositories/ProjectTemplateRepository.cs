using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class ProjectTemplateRepository : GenericRepository<ProjectTemplate>, IProjectTemplateRepository
{
    public ProjectTemplateRepository(AppDbContext context) : base(context) { }

    public async Task<ProjectTemplate?> GetByNameAsync(string name)
        => await _set.FirstOrDefaultAsync(t => t.Name == name);

    public async Task<bool> NameExistsAsync(string name, int? excludeTemplateId = null)
        => await _set.AnyAsync(t => t.Name == name && (excludeTemplateId == null || t.Id != excludeTemplateId));

    public async Task<ProjectTemplate?> GetWithColumnsAsync(int templateId)
        => await _set
            .Include(t => t.Columns.OrderBy(c => c.Position))
            .FirstOrDefaultAsync(t => t.Id == templateId);

    public async Task<IReadOnlyList<ProjectTemplate>> GetAllWithColumnsAsync()
        => await _set.AsNoTracking()
            .Include(t => t.Columns.OrderBy(c => c.Position))
            .OrderBy(t => t.Name)
            .ToListAsync();
}
