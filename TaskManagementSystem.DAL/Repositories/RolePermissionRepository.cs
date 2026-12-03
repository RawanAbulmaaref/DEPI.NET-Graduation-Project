using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class RolePermissionRepository : GenericRepository<RolePermission>, IRolePermissionRepository
{
    public RolePermissionRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<RolePermission>> GetByRoleAsync(int roleId)
        => await _set.AsNoTracking()
            .Include(rp => rp.Permission)
            .Where(rp => rp.RoleId == roleId)
            .ToListAsync();

    public async Task<IReadOnlyList<RolePermission>> GetByPermissionAsync(int permissionId)
        => await _set.AsNoTracking()
            .Include(rp => rp.Role)
            .Where(rp => rp.PermissionId == permissionId)
            .ToListAsync();

    public async Task<bool> ExistsAsync(int roleId, int permissionId)
        => await _set.AnyAsync(rp => rp.RoleId == roleId && rp.PermissionId == permissionId);

    public async Task<bool> RoleHasPermissionAsync(int roleId, string permissionName)
        => await _set.AnyAsync(rp => rp.RoleId == roleId && rp.Permission.Name == permissionName);

    public async Task RemoveAllByRoleAsync(int roleId)
    {
        var items = await _set.Where(rp => rp.RoleId == roleId).ToListAsync();
        _set.RemoveRange(items);
    }
}
