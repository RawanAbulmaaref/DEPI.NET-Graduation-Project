using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface ITaskTemplateRepository : IGenericRepository<TaskTemplate>
{
    Task<IReadOnlyList<TaskTemplate>> GetByProjectAsync(int projectId);

    Task<TaskTemplate?> GetWithChecklistAsync(int templateId);

    Task<bool> NameExistsInProjectAsync(int projectId, string name, int? excludeTemplateId = null);
}