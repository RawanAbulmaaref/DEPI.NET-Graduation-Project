
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface INotificationChannelRepository
    : IGenericRepository<NotificationChannel>
{
    Task<IReadOnlyList<NotificationChannel>> GetByNotificationAsync(
        int notificationId);

    Task<bool> ChannelExistsAsync(int notificationId, string channel);
}
