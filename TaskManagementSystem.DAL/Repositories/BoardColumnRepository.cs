using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class BoardColumnRepository : GenericRepository<BoardColumn>, IBoardColumnRepository
{
    public BoardColumnRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<BoardColumn>> GetByBoardAsync(int boardId)
        => await _set.AsNoTracking()
            .Where(c => c.BoardId == boardId)
            .OrderBy(c => c.Position)
            .ToListAsync();

    public async Task<BoardColumn?> GetCompletionColumnAsync(int boardId)
        => await _set.AsNoTracking()
            .FirstOrDefaultAsync(c => c.BoardId == boardId && c.IsCompletionColumn);

    public async Task<int> GetMaxPositionAsync(int boardId)
        => await _set.Where(c => c.BoardId == boardId).MaxAsync(c => (int?)c.Position) ?? 0;

    public async Task<bool> NameExistsInBoardAsync(int boardId, string name, int? excludeColumnId = null)
        => await _set.AnyAsync(c => c.BoardId == boardId
                                      && c.Name == name
                                      && (excludeColumnId == null || c.Id != excludeColumnId));

    public async Task<int> GetActiveTaskCountAsync(int columnId)
        => await _context.Set<TaskItem>().CountAsync(t => t.ColumnId == columnId && !t.IsArchived);
}
