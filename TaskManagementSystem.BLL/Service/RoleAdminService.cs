using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.DAL.Seed;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class RoleAdminService : IRoleAdminService
{
    private readonly ITeamRoleRepository _roles;
    private readonly IPermissionRepository _permissions;
    private readonly IRolePermissionRepository _rolePermissions;
    private readonly IUnitOfWork _uow;

    public RoleAdminService(ITeamRoleRepository roles,
                            IPermissionRepository permissions,
                            IRolePermissionRepository rolePermissions,
                            IUnitOfWork uow)
    {
        _roles = roles;
        _permissions = permissions;
        _rolePermissions = rolePermissions;
        _uow = uow;
    }

    public async Task<RoleMatrixDto> GetMatrixAsync()
    {
        var roles = await _roles.GetAllOrderedByHierarchyAsync();
        var permissions = (await _permissions.GetAllAsync()).OrderBy(p => p.Name).ToList();
        var granted = await _rolePermissions.GetAllAsync();

        return new RoleMatrixDto
        {
            Roles = roles.Select(r => new TeamRoleDto
            {
                Id = r.Id,
                Name = r.Name,
                Level = r.HierarchyLevel,
                Description = r.Description
            }).ToList(),

            Groups = permissions
                .GroupBy(p => p.Name.Contains('.') ? p.Name.Substring(0, p.Name.IndexOf('.')) : "Other")
                .Select(g => new PermissionGroupDto
                {
                    Name = g.Key,
                    Permissions = g.Select(p => new PermissionDto
                    {
                        Id = p.Id,
                        Name = p.Name,
                        Description = p.Description
                    }).ToList()
                })
                .ToList(),

            Granted = granted
                .GroupBy(rp => rp.RoleId)
                .ToDictionary(g => g.Key, g => g.Select(rp => rp.PermissionId).ToHashSet())
        };
    }

    public async Task<ServiceResult> SaveRolePermissionsAsync(int roleId, IEnumerable<int> permissionIds)
    {
        var role = await _roles.GetByIdAsync(roleId);
        if (role == null) return ServiceResult.Fail("Role not found.");

        // The Owner always keeps everything, so nobody can lock a workspace by editing this
        if (role.Name == RoleNames.Owner)
            return ServiceResult.Fail("The Owner role can't be changed.");

        var validIds = (await _permissions.GetAllAsync()).Select(p => p.Id).ToHashSet();
        var wanted = (permissionIds ?? Enumerable.Empty<int>()).Where(validIds.Contains).ToHashSet();

        // Compare with what is stored and only touch the difference
        // (removing and re-adding the same key in one save would make EF complain)
        var current = await _rolePermissions.FindAsync(rp => rp.RoleId == roleId);
        var currentIds = current.Select(rp => rp.PermissionId).ToHashSet();

        foreach (var rp in current.Where(rp => !wanted.Contains(rp.PermissionId)))
            _rolePermissions.Remove(rp);

        foreach (var id in wanted.Where(id => !currentIds.Contains(id)))
            await _rolePermissions.AddAsync(new RolePermission { RoleId = roleId, PermissionId = id });

        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}
