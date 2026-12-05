using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface ITaskCustomFieldValueRepository : IGenericRepository<TaskCustomFieldValue>
{
    Task<IReadOnlyList<TaskCustomFieldValue>> GetByTaskAsync(int taskId);

    Task<int> CountByFieldAsync(int customFieldId);

    Task RemoveAllByTaskAsync(int taskId);
}