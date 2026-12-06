
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Services;

public class NotificationChannelService : INotificationChannelService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationChannelRepository _channelRepository;

    public NotificationChannelService(
        IUnitOfWork unitOfWork,
        INotificationChannelRepository channelRepository)
    {
        _unitOfWork = unitOfWork;
        _channelRepository = channelRepository;
    }

    public async Task<IReadOnlyList<NotificationChannel>> GetByNotificationAsync(
        int notificationId)
    {
        if (notificationId <= 0)
            throw new ArgumentException("Invalid notification ID.");

        return await _channelRepository.GetByNotificationAsync(notificationId);
    }

    public async Task<bool> ChannelExistsAsync(
        int notificationId,
        string channel)
    {
        if (notificationId <= 0)
            throw new ArgumentException("Invalid notification ID.");

        if (string.IsNullOrWhiteSpace(channel))
            throw new ArgumentException("Channel name is required.");

        return await _channelRepository.ChannelExistsAsync(
            notificationId, channel.Trim());
    }

    public async Task AddChannelAsync(int notificationId, string channel)
    {
        if (notificationId <= 0)
            throw new ArgumentException("Invalid notification ID.");

        if (string.IsNullOrWhiteSpace(channel))
            throw new ArgumentException("Channel name is required.");

        channel = channel.Trim();

        var exists = await _channelRepository.ChannelExistsAsync(
            notificationId, channel);

        if (exists)
            return;

        await _unitOfWork.Repository<NotificationChannel>().AddAsync(
            new NotificationChannel
            {
                NotificationId = notificationId,
                Channel = channel
            });

        await _unitOfWork.SaveChangesAsync();
    }
}
