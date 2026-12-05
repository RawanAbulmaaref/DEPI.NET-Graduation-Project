using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class WorkspaceRepository : GenericRepository<Workspace>, IWorkspaceRepository
{
    public WorkspaceRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<Workspace>> GetByOwnerAsync(string ownerId)
        => await _set.AsNoTracking()
            .Where(w => w.OwnerId == ownerId)
            .OrderBy(w => w.Name)
            .ToListAsync();

    public async Task<IReadOnlyList<Workspace>> GetAccessibleByUserAsync(string userId)
        => await _set.AsNoTracking()
            .Where(w => w.OwnerId == userId
                        || w.Teams.Any(t => t.Memberships.Any(m => m.UserId == userId)))
            .OrderBy(w => w.Name)
            .ToListAsync();

    public async Task<Workspace?> GetWithTeamsAsync(int workspaceId)
        => await _set.Include(w => w.Teams).FirstOrDefaultAsync(w => w.Id == workspaceId);

    public async Task<Workspace?> GetWithProjectsAsync(int workspaceId)
        => await _set.Include(w => w.Projects).FirstOrDefaultAsync(w => w.Id == workspaceId);

    public async Task<bool> NameExistsForOwnerAsync(string ownerId, string name, int? excludeWorkspaceId = null)
        => await _set.AnyAsync(w => w.OwnerId == ownerId
                                      && w.Name == name
                                      && (excludeWorkspaceId == null || w.Id != excludeWorkspaceId));
}
