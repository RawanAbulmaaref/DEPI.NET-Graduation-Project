using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class TeamRoleRepository : GenericRepository<TeamRole>, ITeamRoleRepository
{
    public TeamRoleRepository(AppDbContext context) : base(context) { }

    public async Task<TeamRole?> GetByNameAsync(string name)
        => await _set.FirstOrDefaultAsync(r => r.Name == name);

    public async Task<bool> NameExistsAsync(string name, int? excludeRoleId = null)
        => await _set.AnyAsync(r => r.Name == name && (excludeRoleId == null || r.Id != excludeRoleId));

    public async Task<TeamRole?> GetWithPermissionsAsync(int roleId)
        => await _set
            .Include(r => r.RolePermissions).ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(r => r.Id == roleId);

    public async Task<IReadOnlyList<TeamRole>> GetAllOrderedByHierarchyAsync()
        => await _set.AsNoTracking().OrderByDescending(r => r.HierarchyLevel).ToListAsync();
}
