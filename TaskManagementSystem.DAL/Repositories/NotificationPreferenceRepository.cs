
using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class NotificationPreferenceRepository
    : GenericRepository<NotificationPreference>, INotificationPreferenceRepository
{
    public NotificationPreferenceRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<NotificationPreference>> GetByUserAsync(
        string userId)
        => await _set
            .AsNoTracking()
            .Where(p => p.UserId == userId)
            .OrderBy(p => p.NotificationType)
            .ToListAsync();

    public async Task<NotificationPreference?> GetByUserAndTypeAsync(
        string userId,
        string notificationType)
        => await _set
            .FirstOrDefaultAsync(p =>
                p.UserId == userId &&
                p.NotificationType == notificationType);
}
