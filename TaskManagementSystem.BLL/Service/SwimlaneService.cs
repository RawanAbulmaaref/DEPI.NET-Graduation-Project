
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class SwimlaneService : ISwimlaneService
{
    private readonly ISwimlaneRepository _swimlanes;
    private readonly IBoardRepository _boards;
    private readonly IProjectRepository _projects;
    private readonly IUnitOfWork _uow;

    public SwimlaneService(
        ISwimlaneRepository swimlanes,
        IBoardRepository boards,
        IProjectRepository projects,
        IUnitOfWork uow)
    {
        _swimlanes = swimlanes;
        _boards = boards;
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

        var accessibleProjects =
            await _projects.GetAccessibleByUserAsync(userId);

        return accessibleProjects.Any(p => p.Id == board.ProjectId);
    }

    public async Task<IReadOnlyList<SwimlaneDto>> GetByBoardAsync(
        string userId,
        int boardId)
    {
        if (!await CanAccessBoardAsync(userId, boardId))
            return new List<SwimlaneDto>();

        var swimlanes = await _swimlanes.GetByBoardAsync(boardId);

        return swimlanes.Select(s => new SwimlaneDto
        {
            Id = s.Id,
            BoardId = s.BoardId,
            Name = s.Name,
            Position = s.Position,
            CategorizationCriterion = s.CategorizationCriterion
        }).ToList();
    }

    public async Task<ServiceResult> CreateAsync(
        string userId,
        SwimlaneFormDto form)
    {
        if (form == null || form.BoardId <= 0)
            return ServiceResult.Fail("Invalid board.");

        if (!await CanAccessBoardAsync(userId, form.BoardId))
            return ServiceResult.Fail(
                "You do not have access to this board.");

        var name = (form.Name ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(name))
            return ServiceResult.Fail(
                "Swimlane name is required.", "Name");

        if (name.Length > 100)
            return ServiceResult.Fail(
                "Swimlane name cannot exceed 100 characters.", "Name");

        if (form.Position < 0)
            return ServiceResult.Fail(
                "Position cannot be negative.", "Position");

        if (form.CategorizationCriterion?.Length > 200)
            return ServiceResult.Fail(
                "Categorization criterion cannot exceed 200 characters.",
                "CategorizationCriterion");

        if (await _swimlanes.NameExistsInBoardAsync(
            form.BoardId, name))
        {
            return ServiceResult.Fail(
                "A swimlane with this name already exists.",
                "Name");
        }

        var existing = await _swimlanes.GetByBoardAsync(form.BoardId);

        var position = Math.Clamp(form.Position, 0, existing.Count);

        var swimlane = new Swimlane
        {
            BoardId = form.BoardId,
            Name = name,
            Position = position,
            CategorizationCriterion = Clean(form.CategorizationCriterion)
        };

        await _swimlanes.AddAsync(swimlane);

        // Shift existing swimlanes to make room for the new one.
        var tracked = _swimlanes.Query()
            .Where(s => s.BoardId == form.BoardId &&
                        s.Id != swimlane.Id &&
                        s.Position >= position)
            .ToList();

        foreach (var item in tracked)
            item.Position++;

        await _uow.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> UpdateAsync(
        string userId,
        int swimlaneId,
        SwimlaneFormDto form)
    {
        var swimlane = await _swimlanes.GetByIdAsync(swimlaneId);

        if (swimlane == null)
            return ServiceResult.Fail("Swimlane not found.");

        if (form == null || form.BoardId != swimlane.BoardId)
            return ServiceResult.Fail("Invalid board.");

        if (!await CanAccessBoardAsync(userId, swimlane.BoardId))
            return ServiceResult.Fail(
                "You do not have access to this board.");

        var name = (form.Name ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(name))
            return ServiceResult.Fail(
                "Swimlane name is required.", "Name");

        if (name.Length > 100)
            return ServiceResult.Fail(
                "Swimlane name cannot exceed 100 characters.", "Name");

        if (form.Position < 0)
            return ServiceResult.Fail(
                "Position cannot be negative.", "Position");

        if (form.CategorizationCriterion?.Length > 200)
            return ServiceResult.Fail(
                "Categorization criterion cannot exceed 200 characters.",
                "CategorizationCriterion");

        if (await _swimlanes.NameExistsInBoardAsync(
            swimlane.BoardId, name, swimlaneId))
        {
            return ServiceResult.Fail(
                "A swimlane with this name already exists.",
                "Name");
        }

        var ordered = _swimlanes.Query()
            .Where(s => s.BoardId == swimlane.BoardId &&
                        s.Id != swimlaneId)
            .OrderBy(s => s.Position)
            .ToList();

        var newPosition = Math.Clamp(form.Position, 0, ordered.Count);

        swimlane.Name = name;
        swimlane.CategorizationCriterion =
            Clean(form.CategorizationCriterion);

        ordered.Insert(newPosition, swimlane);

        for (var i = 0; i < ordered.Count; i++)
            ordered[i].Position = i;

        await _uow.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(
        string userId,
        int swimlaneId)
    {
        var swimlane = await _swimlanes.GetByIdAsync(swimlaneId);

        if (swimlane == null)
            return ServiceResult.Fail("Swimlane not found.");

        if (!await CanAccessBoardAsync(userId, swimlane.BoardId))
            return ServiceResult.Fail(
                "You do not have access to this board.");

        // Do not delete a swimlane that is referenced by tasks.
        // This includes archived tasks.
        var hasTasks = await _uow.Repository<TaskItem>()
            .AnyAsync(t => t.SwimlaneId == swimlaneId);

        if (hasTasks)
            return ServiceResult.Fail(
                "This swimlane cannot be deleted because tasks are assigned to it.");

        var boardId = swimlane.BoardId;

        _swimlanes.Remove(swimlane);

        var remaining = _swimlanes.Query()
            .Where(s => s.BoardId == boardId && s.Id != swimlaneId)
            .OrderBy(s => s.Position)
            .ToList();

        for (var i = 0; i < remaining.Count; i++)
            remaining[i].Position = i;

        await _uow.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    private static string? Clean(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
