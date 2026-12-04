using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface ITaskAssigneeRepository : IGenericRepository<TaskAssignee>
{
    Task<IReadOnlyList<TaskAssignee>> GetByTaskAsync(int taskId);

    Task<IReadOnlyList<TaskAssignee>> GetByUserAsync(string userId);

    Task<bool> ExistsAsync(int taskId, string userId);
    Task RemoveAllByTaskAsync(int taskId);
}