using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface IProjectRepository : IGenericRepository<Project>
{
    Task<IReadOnlyList<Project>> GetByWorkspaceAsync(int workspaceId, bool includeArchived = false);
    Task<IReadOnlyList<Project>> GetArchivedByWorkspaceAsync(int workspaceId);

    // Projects assigned to the team through TeamProjects
    Task<IReadOnlyList<Project>> GetByTeamAsync(int teamId, bool includeArchived = false);

    // Projects created by the user OR assigned to a team the user belongs to
    Task<IReadOnlyList<Project>> GetAccessibleByUserAsync(string userId, bool includeArchived = false);

    Task<Project?> GetWithBoardsAsync(int projectId);

    // Includes Boards, Sprints, Milestones, Labels, CustomFields, TeamProjects (split query)
    Task<Project?> GetWithDetailsAsync(int projectId);

    Task<bool> NameExistsInWorkspaceAsync(int workspaceId, string name, int? excludeProjectId = null);
}
