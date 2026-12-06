using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class PermissionRepository : GenericRepository<Permission>, IPermissionRepository
{
    public PermissionRepository(AppDbContext context) : base(context) { }

    public async Task<Permission?> GetByNameAsync(string name)
        => await _set.FirstOrDefaultAsync(p => p.Name == name);

    public async Task<bool> NameExistsAsync(string name, int? excludePermissionId = null)
        => await _set.AnyAsync(p => p.Name == name && (excludePermissionId == null || p.Id != excludePermissionId));

    public async Task<IReadOnlyList<Permission>> GetByNamesAsync(IEnumerable<string> names)
    {
        var list = names.Distinct().ToList();
        return await _set.AsNoTracking().Where(p => list.Contains(p.Name)).ToListAsync();
    }

    public async Task<IReadOnlyList<Permission>> GetByRoleAsync(int roleId)
        => await _set.AsNoTracking()
            .Where(p => p.RolePermissions.Any(rp => rp.RoleId == roleId))
            .OrderBy(p => p.Name)
            .ToListAsync();
}
