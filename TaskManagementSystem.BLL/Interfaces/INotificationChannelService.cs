
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Interfaces;

public interface INotificationChannelService
{
    Task<IReadOnlyList<NotificationChannel>> GetByNotificationAsync(
        int notificationId);

    Task<bool> ChannelExistsAsync(
        int notificationId,
        string channel);

    Task AddChannelAsync(
        int notificationId,
        string channel);
}
