using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface ITimeEntryRepository : IGenericRepository<TimeEntry>
{
    // Entries that started inside [fromUtc, toUtc)
    Task<IReadOnlyList<TimeEntry>> GetByUserAsync(string userId, DateTime fromUtc, DateTime toUtc);

    // The entry the user has running right now (EndedAt is null), or null
    Task<TimeEntry?> GetRunningAsync(string userId);

    Task<IReadOnlyList<TimeEntry>> GetByTaskAsync(int taskId);

    Task<IReadOnlyList<TimeEntry>> GetByTasksAsync(IEnumerable<int> taskIds);
}
