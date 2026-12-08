using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class CustomFieldAllowedValueRepository : GenericRepository<CustomFieldAllowedValue>, ICustomFieldAllowedValueRepository
{
    public CustomFieldAllowedValueRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<CustomFieldAllowedValue>> GetByFieldAsync(int customFieldId)
        => await _set.AsNoTracking()
            .Where(v => v.CustomFieldId == customFieldId)
            .OrderBy(v => v.Value)
            .ToListAsync();

    public async Task<bool> ValueExistsAsync(int customFieldId, string value, int? excludeValueId = null)
        => await _set.AnyAsync(v => v.CustomFieldId == customFieldId
                                    && v.Value == value
                                    && (excludeValueId == null || v.Id != excludeValueId));

    public async Task RemoveAllByFieldAsync(int customFieldId)
    {
        var items = await _set.Where(v => v.CustomFieldId == customFieldId).ToListAsync();
        _set.RemoveRange(items);
    }
}