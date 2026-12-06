
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class NotificationPreferenceService : INotificationPreferenceService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationPreferenceRepository _preferenceRepository;

    public NotificationPreferenceService(
        IUnitOfWork unitOfWork,
        INotificationPreferenceRepository preferenceRepository)
    {
        _unitOfWork = unitOfWork;
        _preferenceRepository = preferenceRepository;
    }

    public async Task<IReadOnlyList<NotificationPreference>> GetByUserAsync(
        string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("User ID is required.");

        return await _preferenceRepository.GetByUserAsync(userId.Trim());
    }

    public async Task<NotificationPreference?> GetByUserAndTypeAsync(
        string userId,
        string notificationType)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("User ID is required.");

        if (string.IsNullOrWhiteSpace(notificationType))
            throw new ArgumentException("Notification type is required.");

        return await _preferenceRepository.GetByUserAndTypeAsync(
            userId.Trim(), notificationType.Trim());
    }

    public async Task<NotificationPreference> SaveAsync(
        NotificationPreference preference)
    {
        ArgumentNullException.ThrowIfNull(preference);

        if (string.IsNullOrWhiteSpace(preference.UserId))
            throw new ArgumentException("User ID is required.");

        if (string.IsNullOrWhiteSpace(preference.NotificationType))
            throw new ArgumentException("Notification type is required.");

        if (string.IsNullOrWhiteSpace(preference.DigestFrequency))
            throw new ArgumentException("Digest frequency is required.");

        if (preference.ReminderLeadMinutes < 0)
            throw new ArgumentException("Reminder lead minutes cannot be negative.");

        preference.UserId = preference.UserId.Trim();
        preference.NotificationType = preference.NotificationType.Trim();
        preference.DigestFrequency = preference.DigestFrequency.Trim();

        var existing = await _preferenceRepository.GetByUserAndTypeAsync(
            preference.UserId,
            preference.NotificationType);

        var repository = _unitOfWork.Repository<NotificationPreference>();

        if (existing is null)
        {
            await repository.AddAsync(preference);
        }
        else
        {
            existing.InAppEnabled = preference.InAppEnabled;
            existing.EmailEnabled = preference.EmailEnabled;
            existing.DigestFrequency = preference.DigestFrequency;
            existing.ReminderLeadMinutes = preference.ReminderLeadMinutes;

            repository.Update(existing);
            preference = existing;
        }

        await _unitOfWork.SaveChangesAsync();

        return preference;
    }
}

