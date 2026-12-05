using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface ITaskTemplateChecklistItemRepository : IGenericRepository<TaskTemplateChecklistItem>
{
    Task<IReadOnlyList<TaskTemplateChecklistItem>> GetByTemplateAsync(int templateId);

    Task<int> GetNextPositionAsync(int templateId);

    Task RemoveAllByTemplateAsync(int templateId);
}