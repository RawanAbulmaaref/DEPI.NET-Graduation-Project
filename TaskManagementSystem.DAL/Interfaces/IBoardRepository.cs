using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface IBoardRepository : IGenericRepository<Board>
{
    Task<IReadOnlyList<Board>> GetByProjectAsync(int projectId);
    Task<Board?> GetWithColumnsAsync(int boardId);
    Task<Board?> GetWithColumnsAndSwimlanesAsync(int boardId);
    Task<int> GetMaxDisplayOrderAsync(int projectId);
    Task<bool> NameExistsInProjectAsync(int projectId, string name, int? excludeBoardId = null);
}
