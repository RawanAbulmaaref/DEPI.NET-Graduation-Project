using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface ITeamRoleRepository : IGenericRepository<TeamRole>
{
    Task<TeamRole?> GetByNameAsync(string name);
    Task<bool> NameExistsAsync(string name, int? excludeRoleId = null);

    // Includes RolePermissions + Permission
    Task<TeamRole?> GetWithPermissionsAsync(int roleId);

    // Highest HierarchyLevel first
    Task<IReadOnlyList<TeamRole>> GetAllOrderedByHierarchyAsync();
}
