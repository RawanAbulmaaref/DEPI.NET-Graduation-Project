using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface IPermissionRepository : IGenericRepository<Permission>
{
    Task<Permission?> GetByNameAsync(string name);
    Task<bool> NameExistsAsync(string name, int? excludePermissionId = null);
    Task<IReadOnlyList<Permission>> GetByNamesAsync(IEnumerable<string> names);
    Task<IReadOnlyList<Permission>> GetByRoleAsync(int roleId);
}
