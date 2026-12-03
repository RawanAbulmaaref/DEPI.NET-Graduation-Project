using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class SwimlaneRepository : GenericRepository<Swimlane>, ISwimlaneRepository
{
    public SwimlaneRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<Swimlane>> GetByBoardAsync(int boardId)
        => await _set.AsNoTracking()
            .Where(s => s.BoardId == boardId)
            .OrderBy(s => s.Position)
            .ToListAsync();

    public async Task<int> GetMaxPositionAsync(int boardId)
        => await _set.Where(s => s.BoardId == boardId).MaxAsync(s => (int?)s.Position) ?? 0;

    public async Task<bool> NameExistsInBoardAsync(int boardId, string name, int? excludeSwimlaneId = null)
        => await _set.AnyAsync(s => s.BoardId == boardId
                                      && s.Name == name
                                      && (excludeSwimlaneId == null || s.Id != excludeSwimlaneId));
}
