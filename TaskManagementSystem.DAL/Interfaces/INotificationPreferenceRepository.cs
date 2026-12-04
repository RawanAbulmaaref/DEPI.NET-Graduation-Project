
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface INotificationPreferenceRepository
    : IGenericRepository<NotificationPreference>
{
    Task<IReadOnlyList<NotificationPreference>> GetByUserAsync(string userId);

    Task<NotificationPreference?> GetByUserAndTypeAsync(
        string userId,
        string notificationType);
}
