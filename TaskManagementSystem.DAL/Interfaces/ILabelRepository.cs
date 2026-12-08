using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface ILabelRepository : IGenericRepository<Label>
{
    Task<IReadOnlyList<Label>> GetByProjectAsync(int projectId);
    Task<IReadOnlyList<Label>> GetByIdsAsync(IEnumerable<int> labelIds);
    Task<bool> NameExistsInProjectAsync(int projectId, string name, int? excludeLabelId = null);
}
