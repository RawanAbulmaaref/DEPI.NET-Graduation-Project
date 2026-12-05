using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface IProjectTemplateRepository : IGenericRepository<ProjectTemplate>
{
    Task<ProjectTemplate?> GetByNameAsync(string name);
    Task<bool> NameExistsAsync(string name, int? excludeTemplateId = null);

    // Includes Columns ordered by Position
    Task<ProjectTemplate?> GetWithColumnsAsync(int templateId);
    Task<IReadOnlyList<ProjectTemplate>> GetAllWithColumnsAsync();
}
