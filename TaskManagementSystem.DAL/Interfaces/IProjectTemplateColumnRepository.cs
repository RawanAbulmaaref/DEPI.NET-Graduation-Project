using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface IProjectTemplateColumnRepository : IGenericRepository<ProjectTemplateColumn>
{
    Task<IReadOnlyList<ProjectTemplateColumn>> GetByTemplateAsync(int templateId);
    Task<int> GetMaxPositionAsync(int templateId);
    Task<bool> NameExistsInTemplateAsync(int templateId, string name, int? excludeColumnId = null);
}
