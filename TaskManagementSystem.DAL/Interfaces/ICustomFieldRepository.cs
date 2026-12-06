using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface ICustomFieldRepository : IGenericRepository<CustomField>
{
    Task<IReadOnlyList<CustomField>> GetByProjectAsync(int projectId);
    Task<bool> NameExistsInProjectAsync(int projectId, string name, int? excludeFieldId = null);
}
