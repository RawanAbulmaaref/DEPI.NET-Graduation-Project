using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface ITaskLabelRepository : IGenericRepository<TaskLabel>
{
    Task<IReadOnlyList<TaskLabel>> GetByTaskAsync(int taskId);
    Task<bool> ExistsAsync(int taskId, int labelId);

    Task<int> CountByLabelAsync(int labelId);

    Task RemoveAllByTaskAsync(int taskId);
}