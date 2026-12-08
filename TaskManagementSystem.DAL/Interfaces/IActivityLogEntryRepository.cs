
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface IActivityLogEntryRepository
    : IGenericRepository<ActivityLogEntry>
{
    Task<IReadOnlyList<ActivityLogEntry>> GetByTaskAsync(int taskId);

    Task<IReadOnlyList<ActivityLogEntry>> GetByProjectAsync(int projectId);

    Task<IReadOnlyList<ActivityLogEntry>> GetByUserAsync(string userId);

    Task<IReadOnlyList<ActivityLogEntry>> GetByDateRangeAsync(
        DateTime startDate,
        DateTime endDate);
}
