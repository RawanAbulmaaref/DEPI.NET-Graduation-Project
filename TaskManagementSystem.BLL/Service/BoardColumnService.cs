
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class BoardColumnService : IBoardColumnService
{
    private readonly IBoardRepository _boards;
    private readonly IBoardColumnRepository _columns;
    private readonly IProjectRepository _projects;
    private readonly IUnitOfWork _uow;

    public BoardColumnService(
        IBoardRepository boards,
        IBoardColumnRepository columns,
        IProjectRepository projects,
        IUnitOfWork uow)
    {
        _boards = boards;
        _columns = columns;
        _projects = projects;
        _uow = uow;
    }

    private async Task<bool> CanAccessBoardAsync(
        string userId,
        int boardId)
    {
        var board = await _boards.GetByIdAsync(boardId);

        if (board == null)
            return false;

        var projects = await _projects.GetAccessibleByUserAsync(userId);

        return projects.Any(p => p.Id == board.ProjectId);
    }

    public async Task<IReadOnlyList<BoardColumnDto>> GetByBoardAsync(
        string userId,
        int boardId)
    {
        if (!await CanAccessBoardAsync(userId, boardId))
            return new List<BoardColumnDto>();

        var columns = await _columns.GetByBoardAsync(boardId);

        return columns.Select(c => new BoardColumnDto
        {
            Id = c.Id,
            BoardId = c.BoardId,
            Name = c.Name,
            Position = c.Position,
            WipLimit = c.WipLimit,
            IsCompletionColumn = c.IsCompletionColumn
        }).ToList();
    }

    public async Task<ServiceResult> CreateAsync(
        string userId,
        BoardColumnFormDto form)
    {
        if (form == null || form.BoardId <= 0)
            return ServiceResult.Fail("Invalid board.");

        if (!await CanAccessBoardAsync(userId, form.BoardId))
            return ServiceResult.Fail("You do not have access to this board.");

        var name = (form.Name ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(name))
            return ServiceResult.Fail("Column name is required.", "Name");

        if (name.Length > 100)
            return ServiceResult.Fail(
                "Column name cannot exceed 100 characters.", "Name");

        if (form.WipLimit.HasValue && form.WipLimit.Value <= 0)
            return ServiceResult.Fail(
                "WIP limit must be greater than zero.", "WipLimit");

        if (await _columns.NameExistsInBoardAsync(form.BoardId, name))
            return ServiceResult.Fail(
                "A column with this name already exists.", "Name");

        var existing = await _columns.GetByBoardAsync(form.BoardId);

        var column = new BoardColumn
        {
            BoardId = form.BoardId,
            Name = name,
            Position = existing.Count == 0
                ? 0
                : existing.Max(c => c.Position) + 1,
            WipLimit = form.WipLimit,
            IsCompletionColumn = form.IsCompletionColumn
        };

        if (column.IsCompletionColumn)
            await ClearCompletionColumnAsync(form.BoardId);

        await _columns.AddAsync(column);
        await _uow.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> UpdateAsync(
        string userId,
        int columnId,
        BoardColumnFormDto form)
    {
        var column = await _columns.GetByIdAsync(columnId);

        if (column == null)
            return ServiceResult.Fail("Column not found.");

        if (form == null || form.BoardId != column.BoardId)
            return ServiceResult.Fail("Invalid board.");

        if (!await CanAccessBoardAsync(userId, column.BoardId))
            return ServiceResult.Fail("You do not have access to this board.");

        var name = (form.Name ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(name))
            return ServiceResult.Fail("Column name is required.", "Name");

        if (name.Length > 100)
            return ServiceResult.Fail(
                "Column name cannot exceed 100 characters.", "Name");

        if (form.WipLimit.HasValue && form.WipLimit.Value <= 0)
            return ServiceResult.Fail(
                "WIP limit must be greater than zero.", "WipLimit");

        if (await _columns.NameExistsInBoardAsync(
            column.BoardId, name, columnId))
        {
            return ServiceResult.Fail(
                "A column with this name already exists.", "Name");
        }

        column.Name = name;
        column.WipLimit = form.WipLimit;

        if (form.IsCompletionColumn)
            await ClearCompletionColumnAsync(column.BoardId);

        column.IsCompletionColumn = form.IsCompletionColumn;

        var orderedColumns = _columns.Query()
            .Where(c => c.BoardId == column.BoardId && c.Id != columnId)
            .OrderBy(c => c.Position)
            .ToList();

        var targetPosition = Math.Clamp(
            form.Position, 0, orderedColumns.Count);

        orderedColumns.Insert(targetPosition, column);

        for (var i = 0; i < orderedColumns.Count; i++)
            orderedColumns[i].Position = i;

        await _uow.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(
        string userId,
        int columnId)
    {
        var column = await _columns.GetByIdAsync(columnId);

        if (column == null)
            return ServiceResult.Fail("Column not found.");

        if (!await CanAccessBoardAsync(userId, column.BoardId))
            return ServiceResult.Fail("You do not have access to this board.");

        // Prevent deleting a column that is referenced by any task,
        // including archived tasks.
        var hasTasks = await _uow.Repository<TaskItem>()
            .AnyAsync(t => t.ColumnId == columnId);

        if (hasTasks)
            return ServiceResult.Fail(
                "This column cannot be deleted because it contains tasks.");

        if (column.IsCompletionColumn)
            return ServiceResult.Fail(
                "Choose another completion column before deleting this one.");

        _columns.Remove(column);

        var remainingColumns = _columns.Query()
            .Where(c => c.BoardId == column.BoardId && c.Id != columnId)
            .OrderBy(c => c.Position)
            .ToList();

        for (var i = 0; i < remainingColumns.Count; i++)
            remainingColumns[i].Position = i;

        await _uow.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    private async Task ClearCompletionColumnAsync(int boardId)
    {
        var existingCompletion = _columns.Query()
            .Where(c => c.BoardId == boardId && c.IsCompletionColumn)
            .ToList();

        foreach (var existing in existingCompletion)
            existing.IsCompletionColumn = false;

        await Task.CompletedTask;
    }
}
