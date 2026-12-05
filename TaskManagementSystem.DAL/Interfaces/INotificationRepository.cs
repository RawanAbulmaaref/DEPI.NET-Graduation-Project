
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface INotificationRepository : IGenericRepository<Notification>
{
    Task<IReadOnlyList<Notification>> GetByUserAsync(
        string userId,
        bool unreadOnly = false);

    Task<int> GetUnreadCountAsync(string userId);
}
