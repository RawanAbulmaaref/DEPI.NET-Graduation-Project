
using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class NotificationChannelRepository
    : GenericRepository<NotificationChannel>, INotificationChannelRepository
{
    public NotificationChannelRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<NotificationChannel>> GetByNotificationAsync(
        int notificationId)
        => await _set
            .AsNoTracking()
            .Where(nc => nc.NotificationId == notificationId)
            .OrderBy(nc => nc.Channel)
            .ToListAsync();

    public async Task<bool> ChannelExistsAsync(int notificationId, string channel)
        => await _set.AnyAsync(nc =>
            nc.NotificationId == notificationId &&
            nc.Channel == channel);
}
