using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

// Join table. Composite key (RoleId, PermissionId): GetByIdAsync(roleId, permissionId)
public interface IRolePermissionRepository : IGenericRepository<RolePermission>
{
    Task<IReadOnlyList<RolePermission>> GetByRoleAsync(int roleId);
    Task<IReadOnlyList<RolePermission>> GetByPermissionAsync(int permissionId);
    Task<bool> ExistsAsync(int roleId, int permissionId);
    Task<bool> RoleHasPermissionAsync(int roleId, string permissionName);
    Task RemoveAllByRoleAsync(int roleId);
}
