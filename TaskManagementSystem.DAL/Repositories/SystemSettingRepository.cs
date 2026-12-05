using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class SystemSettingRepository : GenericRepository<SystemSetting>, ISystemSettingRepository
{
    public SystemSettingRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<SystemSetting>> GetAllOrderedAsync()
        => await _set.AsNoTracking().OrderBy(s => s.Name).ToListAsync();

    public async Task<SystemSetting?> GetByNameAsync(string name)
        => await _set.FirstOrDefaultAsync(s => s.Name == name);

    public async Task<string?> GetValueAsync(string name)
        => await _set.AsNoTracking()
            .Where(s => s.Name == name)
            .Select(s => s.Value)
            .FirstOrDefaultAsync();
}
