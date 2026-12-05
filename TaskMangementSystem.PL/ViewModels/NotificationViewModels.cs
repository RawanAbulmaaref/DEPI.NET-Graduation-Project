using TaskManagementSystem.Domain.Entities;

namespace TaskMangementSystem.PL.ViewModels;

public class NotificationsViewModel
{
    public IReadOnlyList<Notification> Notifications { get; set; }
        = Array.Empty<Notification>();

    public int UnreadCount { get; set; }

    public bool ShowUnreadOnly { get; set; }
}