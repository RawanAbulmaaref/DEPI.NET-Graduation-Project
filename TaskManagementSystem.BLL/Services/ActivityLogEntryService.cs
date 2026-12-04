
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Services;

public class ActivityLogEntryService : IActivityLogEntryService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IActivityLogEntryRepository _activityLogRepository;

    public ActivityLogEntryService(
        IUnitOfWork unitOfWork,
        IActivityLogEntryRepository activityLogRepository)
    {
        _unitOfWork = unitOfWork;
        _activityLogRepository = activityLogRepository;
    }

    public async Task<IReadOnlyList<ActivityLogEntry>> GetByTaskAsync(
        int taskId)
    {
        if (taskId <= 0)
            throw new ArgumentException("Invalid task ID.");

        return await _activityLogRepository.GetByTaskAsync(taskId);
    }

    public async Task<IReadOnlyList<ActivityLogEntry>> GetByProjectAsync(
        int projectId)
    {
        if (projectId <= 0)
            throw new ArgumentException("Invalid project ID.");

        return await _activityLogRepository.GetByProjectAsync(projectId);
    }

    public async Task<IReadOnlyList<ActivityLogEntry>> GetByUserAsync(
        string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("User ID is required.");

        return await _activityLogRepository.GetByUserAsync(userId.Trim());
    }

    public async Task<IReadOnlyList<ActivityLogEntry>> GetByDateRangeAsync(
        DateTime startDate,
        DateTime endDate)
    {
        if (startDate > endDate)
            throw new ArgumentException(
                "Start date cannot be later than end date.");

        return await _activityLogRepository.GetByDateRangeAsync(
            startDate, endDate);
    }

    public async Task<ActivityLogEntry> CreateAsync(ActivityLogEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (string.IsNullOrWhiteSpace(entry.ActionType))
            throw new ArgumentException("Action type is required.");

        if (entry.TaskId.HasValue && entry.TaskId.Value <= 0)
            throw new ArgumentException("Invalid task ID.");

        if (entry.ProjectId.HasValue && entry.ProjectId.Value <= 0)
            throw new ArgumentException("Invalid project ID.");

        entry.ActionType = entry.ActionType.Trim();

        if (entry.UserId is not null)
            entry.UserId = entry.UserId.Trim();

        entry.Timestamp = DateTime.UtcNow;

        await _unitOfWork.Repository<ActivityLogEntry>().AddAsync(entry);
        await _unitOfWork.SaveChangesAsync();

        return entry;
    }
}
