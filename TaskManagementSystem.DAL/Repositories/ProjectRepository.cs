using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class ProjectRepository : GenericRepository<Project>, IProjectRepository
{
    public ProjectRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<Project>> GetByWorkspaceAsync(int workspaceId, bool includeArchived = false)
        => await _set.AsNoTracking()
            .Where(p => p.WorkspaceId == workspaceId && (includeArchived || !p.IsArchived))
            .OrderBy(p => p.Name)
            .ToListAsync();

    public async Task<IReadOnlyList<Project>> GetArchivedByWorkspaceAsync(int workspaceId)
        => await _set.AsNoTracking()
            .Where(p => p.WorkspaceId == workspaceId && p.IsArchived)
            .OrderByDescending(p => p.ArchivedAt)
            .ToListAsync();

    public async Task<IReadOnlyList<Project>> GetByTeamAsync(int teamId, bool includeArchived = false)
        => await _set.AsNoTracking()
            .Where(p => p.TeamProjects.Any(tp => tp.TeamId == teamId) && (includeArchived || !p.IsArchived))
            .OrderBy(p => p.Name)
            .ToListAsync();

    public async Task<IReadOnlyList<Project>> GetAccessibleByUserAsync(string userId, bool includeArchived = false)
        => await _set.AsNoTracking()
            .Where(p => (p.CreatedById == userId
                         || p.TeamProjects.Any(tp => tp.Team.Memberships.Any(m => m.UserId == userId)))
                        && (includeArchived || !p.IsArchived))
            .OrderBy(p => p.Name)
            .ToListAsync();

    public async Task<Project?> GetWithBoardsAsync(int projectId)
        => await _set
            .Include(p => p.Boards.OrderBy(b => b.DisplayOrder))
            .FirstOrDefaultAsync(p => p.Id == projectId);

    public async Task<Project?> GetWithDetailsAsync(int projectId)
        => await _set
            .Include(p => p.Boards.OrderBy(b => b.DisplayOrder))
            .Include(p => p.Sprints)
            .Include(p => p.Milestones)
            .Include(p => p.Labels)
            .Include(p => p.CustomFields)
            .Include(p => p.TeamProjects)
            .AsSplitQuery()
            .FirstOrDefaultAsync(p => p.Id == projectId);

    public async Task<bool> NameExistsInWorkspaceAsync(int workspaceId, string name, int? excludeProjectId = null)
        => await _set.AnyAsync(p => p.WorkspaceId == workspaceId
                                      && p.Name == name
                                      && (excludeProjectId == null || p.Id != excludeProjectId));
}
