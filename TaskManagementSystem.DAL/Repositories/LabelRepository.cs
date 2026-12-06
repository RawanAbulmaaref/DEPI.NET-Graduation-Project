using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class LabelRepository : GenericRepository<Label>, ILabelRepository
{
    public LabelRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<Label>> GetByProjectAsync(int projectId)
        => await _set.AsNoTracking()
            .Where(l => l.ProjectId == projectId)
            .OrderBy(l => l.Name)
            .ToListAsync();

    public async Task<IReadOnlyList<Label>> GetByIdsAsync(IEnumerable<int> labelIds)
    {
        var ids = labelIds.Distinct().ToList();
        return await _set.AsNoTracking().Where(l => ids.Contains(l.Id)).ToListAsync();
    }

    public async Task<bool> NameExistsInProjectAsync(int projectId, string name, int? excludeLabelId = null)
        => await _set.AnyAsync(l => l.ProjectId == projectId
                                      && l.Name == name
                                      && (excludeLabelId == null || l.Id != excludeLabelId));
}
