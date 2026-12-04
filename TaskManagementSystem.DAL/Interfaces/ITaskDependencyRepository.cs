using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface ITaskDependencyRepository : IGenericRepository<TaskDependency>
{
    Task<IReadOnlyList<TaskDependency>> GetPredecessorsAsync(int taskId);

    Task<IReadOnlyList<TaskDependency>> GetSuccessorsAsync(int taskId);

    Task<IReadOnlyList<TaskDependency>> GetByProjectAsync(int projectId);

    Task<bool> ExistsAsync(int successorTaskId, int predecessorTaskId);

    Task<bool> WouldCreateCycleAsync(int successorTaskId, int predecessorTaskId);

    Task RemoveAllByTaskAsync(int taskId);
}