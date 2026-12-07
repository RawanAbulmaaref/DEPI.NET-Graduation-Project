using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class SavedFilterRepository : GenericRepository<SavedFilter>, ISavedFilterRepository
{
    public SavedFilterRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<SavedFilter>> GetByUserAsync(string userId, int? projectId = null)
        => await _set.AsNoTracking()
            .Where(f => f.UserId == userId && (projectId == null || f.ProjectId == projectId))
            .OrderBy(f => f.Name)
            .ToListAsync();

    public async Task<IReadOnlyList<SavedFilter>> GetVisibleAsync(string userId, int? projectId, string sharedScope)
        => await _set.AsNoTracking()
            .Where(f => f.UserId == userId
                        || (projectId != null && f.ProjectId == projectId && f.SharingScope == sharedScope))
            .Where(f => projectId == null || f.ProjectId == null || f.ProjectId == projectId)
            .OrderBy(f => f.Name)
            .ToListAsync();

    public async Task<bool> NameExistsAsync(string userId, int? projectId, string name, int? excludeFilterId = null)
        => await _set.AnyAsync(f => f.UserId == userId
                                    && f.ProjectId == projectId
                                    && f.Name == name
                                    && (excludeFilterId == null || f.Id != excludeFilterId));
}
