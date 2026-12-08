using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface ISwimlaneRepository : IGenericRepository<Swimlane>
{
    Task<IReadOnlyList<Swimlane>> GetByBoardAsync(int boardId);
    Task<int> GetMaxPositionAsync(int boardId);

    // Unique index (BoardId, Name)
    Task<bool> NameExistsInBoardAsync(int boardId, string name, int? excludeSwimlaneId = null);
}
