using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface ISystemSettingRepository : IGenericRepository<SystemSetting>
{
    Task<IReadOnlyList<SystemSetting>> GetAllOrderedAsync();
    Task<SystemSetting?> GetByNameAsync(string name);

    // Returns the Value of the setting, or null when it does not exist
    Task<string?> GetValueAsync(string name);
}
