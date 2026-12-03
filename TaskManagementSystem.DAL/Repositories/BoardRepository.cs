using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class BoardRepository : GenericRepository<Board>, IBoardRepository
{
    public BoardRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<Board>> GetByProjectAsync(int projectId)
        => await _set.AsNoTracking()
            .Where(b => b.ProjectId == projectId)
            .OrderBy(b => b.DisplayOrder)
            .ToListAsync();

    public async Task<Board?> GetWithColumnsAsync(int boardId)
        => await _set
            .Include(b => b.Columns.OrderBy(c => c.Position))
            .FirstOrDefaultAsync(b => b.Id == boardId);

    public async Task<Board?> GetWithColumnsAndSwimlanesAsync(int boardId)
        => await _set
            .Include(b => b.Columns.OrderBy(c => c.Position))
            .Include(b => b.Swimlanes)
            .AsSplitQuery()
            .FirstOrDefaultAsync(b => b.Id == boardId);

    public async Task<int> GetMaxDisplayOrderAsync(int projectId)
        => await _set.Where(b => b.ProjectId == projectId).MaxAsync(b => (int?)b.DisplayOrder) ?? 0;

    public async Task<bool> NameExistsInProjectAsync(int projectId, string name, int? excludeBoardId = null)
        => await _set.AnyAsync(b => b.ProjectId == projectId
                                      && b.Name == name
                                      && (excludeBoardId == null || b.Id != excludeBoardId));
}
