using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface IWorkspaceRepository : IGenericRepository<Workspace>
{
    Task<IReadOnlyList<Workspace>> GetByOwnerAsync(string ownerId);

    // Workspaces the user owns OR belongs to through a team membership
    Task<IReadOnlyList<Workspace>> GetAccessibleByUserAsync(string userId);

    Task<Workspace?> GetWithTeamsAsync(int workspaceId);
    Task<Workspace?> GetWithProjectsAsync(int workspaceId);
    Task<bool> NameExistsForOwnerAsync(string ownerId, string name, int? excludeWorkspaceId = null);
}
