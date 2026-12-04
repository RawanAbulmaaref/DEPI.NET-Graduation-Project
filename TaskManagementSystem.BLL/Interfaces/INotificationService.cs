
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Interfaces;

public interface INotificationService
{
    Task<IReadOnlyList<Notification>> GetByUserAsync(
        string userId,
        bool unreadOnly = false);

    Task<int> GetUnreadCountAsync(string userId);

    Task<Notification> CreateAsync(Notification notification);

    Task<bool> MarkAsReadAsync(int notificationId, string userId);

    Task<int> MarkAllAsReadAsync(string userId);
}
