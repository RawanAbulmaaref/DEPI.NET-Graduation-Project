
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Services;

public class NotificationService : INotificationService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationRepository _notificationRepository;

    public NotificationService(
        IUnitOfWork unitOfWork,
        INotificationRepository notificationRepository)
    {
        _unitOfWork = unitOfWork;
        _notificationRepository = notificationRepository;
    }

    public async Task<IReadOnlyList<Notification>> GetByUserAsync(
        string userId,
        bool unreadOnly = false)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("User ID is required.", nameof(userId));

        return await _notificationRepository.GetByUserAsync(
            userId.Trim(), unreadOnly);
    }

    public async Task<int> GetUnreadCountAsync(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("User ID is required.", nameof(userId));

        return await _notificationRepository.GetUnreadCountAsync(userId.Trim());
    }

    public async Task<Notification> CreateAsync(Notification notification)
    {
        ArgumentNullException.ThrowIfNull(notification);

        if (string.IsNullOrWhiteSpace(notification.UserId))
            throw new ArgumentException("User ID is required.");

        if (string.IsNullOrWhiteSpace(notification.Type))
            throw new ArgumentException("Notification type is required.");

        if (string.IsNullOrWhiteSpace(notification.MessageText))
            throw new ArgumentException("Notification message is required.");

        notification.UserId = notification.UserId.Trim();
        notification.Type = notification.Type.Trim();
        notification.MessageText = notification.MessageText.Trim();

        notification.CreatedAt = DateTime.UtcNow;
        notification.IsRead = false;

        await _unitOfWork.Repository<Notification>()
            .AddAsync(notification);

        await _unitOfWork.SaveChangesAsync();

        return notification;
    }

    public async Task<bool> MarkAsReadAsync(
        int notificationId,
        string userId)
    {
        if (notificationId <= 0)
            throw new ArgumentException("Invalid notification ID.");

        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("User ID is required.");

        var repository = _unitOfWork.Repository<Notification>();

        var notification = await repository.FirstOrDefaultAsync(
            x => x.Id == notificationId && x.UserId == userId);

        if (notification is null)
            return false;

        if (notification.IsRead)
            return true;

        notification.IsRead = true;

        repository.Update(notification);

        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    public async Task<int> MarkAllAsReadAsync(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("User ID is required.");

        var repository = _unitOfWork.Repository<Notification>();

        var notifications = await repository.FindAsync(
            x => x.UserId == userId && !x.IsRead);

        foreach (var notification in notifications)
        {
            notification.IsRead = true;
            repository.Update(notification);
        }

        if (notifications.Count > 0)
            await _unitOfWork.SaveChangesAsync();

        return notifications.Count;
    }
}
