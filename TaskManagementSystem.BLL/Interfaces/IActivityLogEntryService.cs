
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Interfaces;

public interface IActivityLogEntryService
{
    Task<IReadOnlyList<ActivityLogEntry>> GetByTaskAsync(int taskId);

    Task<IReadOnlyList<ActivityLogEntry>> GetByProjectAsync(int projectId);

    Task<IReadOnlyList<ActivityLogEntry>> GetByUserAsync(string userId);

    Task<IReadOnlyList<ActivityLogEntry>> GetByDateRangeAsync(
        DateTime startDate,
        DateTime endDate);

    Task<ActivityLogEntry> CreateAsync(ActivityLogEntry entry);
}
