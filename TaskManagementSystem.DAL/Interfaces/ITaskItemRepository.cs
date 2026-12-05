using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface ITaskItemRepository : IGenericRepository<TaskItem>
{
    Task<IReadOnlyList<TaskItem>> GetBoardTasksAsync(int boardId);

    Task<IReadOnlyList<TaskItem>> GetActiveByColumnAsync(int columnId);

    Task<List<TaskItem>> GetActiveByColumnForUpdateAsync(int columnId, int? excludeTaskId = null);

    Task<TaskItem?> GetDetailsAsync(int taskId);

    Task<TaskItem?> GetForUpdateAsync(int taskId);

    Task<int> GetNextBoardPositionAsync(int columnId);

    Task<IReadOnlyList<TaskItem>> GetByProjectAsync(int projectId, bool includeArchived = false);
    Task<IReadOnlyList<TaskItem>> GetBySprintAsync(int sprintId);
}