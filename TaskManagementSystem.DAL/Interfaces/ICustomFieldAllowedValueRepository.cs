using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface ICustomFieldAllowedValueRepository : IGenericRepository<CustomFieldAllowedValue>
{
    Task<IReadOnlyList<CustomFieldAllowedValue>> GetByFieldAsync(int customFieldId);

    Task<bool> ValueExistsAsync(int customFieldId, string value, int? excludeValueId = null);

    Task RemoveAllByFieldAsync(int customFieldId);
}