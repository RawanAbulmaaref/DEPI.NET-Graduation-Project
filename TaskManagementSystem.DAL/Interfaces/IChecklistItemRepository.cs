using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface IChecklistItemRepository : IGenericRepository<ChecklistItem>
{
    Task<IReadOnlyList<ChecklistItem>> GetByTaskAsync(int taskId);

    Task<int> GetNextPositionAsync(int taskId);

    Task<(int Total, int Done)> GetProgressAsync(int taskId);

    Task<bool> AreAllCompletedAsync(int taskId);
}