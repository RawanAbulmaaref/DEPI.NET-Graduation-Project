
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Interfaces;

public interface INotificationPreferenceService
{
    Task<IReadOnlyList<NotificationPreference>> GetByUserAsync(
        string userId);

    Task<NotificationPreference?> GetByUserAndTypeAsync(
        string userId,
        string notificationType);

    Task<NotificationPreference> SaveAsync(
        NotificationPreference preference);
}
