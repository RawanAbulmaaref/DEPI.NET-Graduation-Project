using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class CustomFieldRepository : GenericRepository<CustomField>, ICustomFieldRepository
{
    public CustomFieldRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<CustomField>> GetByProjectAsync(int projectId)
        => await _set.AsNoTracking()
            .Where(f => f.ProjectId == projectId)
            .OrderBy(f => f.Name)
            .ToListAsync();

    public async Task<bool> NameExistsInProjectAsync(int projectId, string name, int? excludeFieldId = null)
        => await _set.AnyAsync(f => f.ProjectId == projectId
                                      && f.Name == name
                                      && (excludeFieldId == null || f.Id != excludeFieldId));
}
