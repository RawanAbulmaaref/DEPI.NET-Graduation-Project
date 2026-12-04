using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class TaskItemRepository : GenericRepository<TaskItem>, ITaskItemRepository
{
    public TaskItemRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<TaskItem>> GetBoardTasksAsync(int boardId)
        => await _set.AsNoTracking()
            .Where(t => t.Column.BoardId == boardId && !t.IsArchived)
            .Include(t => t.Labels).ThenInclude(l => l.Label)
            .Include(t => t.Assignees).ThenInclude(a => a.User)
            .Include(t => t.ChecklistItems)
            .AsSplitQuery()
            .OrderBy(t => t.BoardPosition)
            .ToListAsync();

    public async Task<IReadOnlyList<TaskItem>> GetActiveByColumnAsync(int columnId)
        => await _set.AsNoTracking()
            .Where(t => t.ColumnId == columnId && !t.IsArchived)
            .OrderBy(t => t.BoardPosition)
            .ToListAsync();

    public async Task<List<TaskItem>> GetActiveByColumnForUpdateAsync(int columnId, int? excludeTaskId = null)
        => await _set
            .Where(t => t.ColumnId == columnId
                        && !t.IsArchived
                        && (excludeTaskId == null || t.Id != excludeTaskId))
            .OrderBy(t => t.BoardPosition)
            .ToListAsync();

    public async Task<TaskItem?> GetDetailsAsync(int taskId)
        => await _set.AsNoTracking()
            .Include(t => t.Column).ThenInclude(c => c.Board).ThenInclude(b => b.Project)
            .Include(t => t.CreatedBy)
            .Include(t => t.Sprint)
            .Include(t => t.Milestone)
            .Include(t => t.Assignees).ThenInclude(a => a.User)
            .Include(t => t.Labels).ThenInclude(l => l.Label)
            .Include(t => t.ChecklistItems)
            .Include(t => t.CustomFieldValues).ThenInclude(v => v.CustomField)
            .AsSplitQuery()
            .FirstOrDefaultAsync(t => t.Id == taskId);

    public async Task<TaskItem?> GetForUpdateAsync(int taskId)
        => await _set
            .Include(t => t.Assignees)
            .Include(t => t.Labels)
            .Include(t => t.Column).ThenInclude(c => c.Board)
            .AsSplitQuery()
            .FirstOrDefaultAsync(t => t.Id == taskId);

    public async Task<int> GetNextBoardPositionAsync(int columnId)
        => (await _set.Where(t => t.ColumnId == columnId && !t.IsArchived)
                      .MaxAsync(t => (int?)t.BoardPosition) ?? -1) + 1;

    public async Task<IReadOnlyList<TaskItem>> GetByProjectAsync(int projectId, bool includeArchived = false)
        => await _set.AsNoTracking()
            .Where(t => t.Column.Board.ProjectId == projectId && (includeArchived || !t.IsArchived))
            .OrderBy(t => t.CreatedAt)
            .ToListAsync();

    public async Task<IReadOnlyList<TaskItem>> GetBySprintAsync(int sprintId)
        => await _set.AsNoTracking()
            .Where(t => t.SprintId == sprintId && !t.IsArchived)
            .OrderBy(t => t.BoardPosition)
            .ToListAsync();
}