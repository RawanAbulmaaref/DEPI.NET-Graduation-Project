using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface IBoardColumnRepository : IGenericRepository<BoardColumn>
{
    Task<IReadOnlyList<BoardColumn>> GetByBoardAsync(int boardId);
    Task<BoardColumn?> GetCompletionColumnAsync(int boardId);
    Task<int> GetMaxPositionAsync(int boardId);

    // Unique index (BoardId, Name)
    Task<bool> NameExistsInBoardAsync(int boardId, string name, int? excludeColumnId = null);

    // Active (non-archived) task count, used to enforce WipLimit
    Task<int> GetActiveTaskCountAsync(int columnId);
}
