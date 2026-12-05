using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class BoardService : IBoardService
{
    private readonly IUnitOfWork _uow;
    private readonly IBoardRepository _boards;
    private readonly IBoardColumnRepository _columns;
    private readonly ITaskItemRepository _tasks;
    private readonly IProjectRepository _projects;
    private readonly ActivityLogWriter _log;

    public BoardService(
        IUnitOfWork uow,
        IBoardRepository boards,
        IBoardColumnRepository columns,
        ITaskItemRepository tasks,
        IProjectRepository projects)
    {
        _uow = uow;
        _boards = boards;
        _columns = columns;
        _tasks = tasks;
        _projects = projects;
        _log = new ActivityLogWriter(uow);
    }

    public async Task<int?> GetDefaultBoardIdAsync(string userId)
    {
        var projects = await _projects.GetAccessibleByUserAsync(userId);

        foreach (var project in projects)
        {
            var boards = await _boards.GetByProjectAsync(project.Id);

            var firstBoard = boards
                .OrderBy(b => b.DisplayOrder)
                .ThenBy(b => b.Id)
                .FirstOrDefault();

            if (firstBoard != null)
                return firstBoard.Id;
        }

        return null;
    }

    public async Task<int?> GetFirstBoardIdForProjectAsync(
        int projectId,
        string userId)
    {
        var canAccess = await _projects.CanAccessAsync(userId, projectId);

        if (!canAccess)
            return null;

        var boards = await _boards.GetByProjectAsync(projectId);

        return boards
            .OrderBy(b => b.DisplayOrder)
            .ThenBy(b => b.Id)
            .Select(b => (int?)b.Id)
            .FirstOrDefault();
    }

    public async Task<(Board Board, Project Project, IReadOnlyList<TaskItem> Tasks)?> GetBoardAsync(
        int boardId,
        string userId)
    {
        var board = await _boards.GetWithColumnsAndSwimlanesAsync(boardId);

        if (board == null)
            return null;

        var accessibleProjects =
            await _projects.GetAccessibleByUserAsync(userId);

        var project = accessibleProjects
            .FirstOrDefault(p => p.Id == board.ProjectId);

        if (project == null)
            return null;

        var tasks = await _tasks.GetBoardTasksAsync(boardId);

        return (board, project, tasks);
    }

    public async Task<ServiceResult> MoveTaskAsync(
        int taskId,
        int targetColumnId,
        int newPosition,
        string userId)
    {
        var task = await _tasks.GetByIdAsync(taskId);

        if (task == null || task.IsArchived)
            return ServiceResult.Fail("Task not found.");

        var source = await _columns.GetByIdAsync(task.ColumnId);
        var target = await _columns.GetByIdAsync(targetColumnId);

        if (source == null ||
            target == null ||
            source.BoardId != target.BoardId)
        {
            return ServiceResult.Fail("Invalid column.");
        }

        var board = await _boards.GetByIdAsync(source.BoardId);

        if (board == null ||
            !await _projects.CanAccessAsync(userId, board.ProjectId))
        {
            return ServiceResult.Fail(
                "You do not have access to this board.");
        }

        var changesColumn = source.Id != target.Id;

        // Check WIP limit when moving into another column.
        if (changesColumn && target.WipLimit.HasValue)
        {
            var count = await _columns.GetActiveTaskCountAsync(target.Id);

            if (count >= target.WipLimit.Value)
            {
                return ServiceResult.Fail(
                    $"WIP limit reached for \"{target.Name}\" ({target.WipLimit}).");
            }
        }

        var targetTasks = await _tasks.GetActiveByColumnForUpdateAsync(
            target.Id,
            excludeTaskId: task.Id);

        var index = Math.Clamp(newPosition, 0, targetTasks.Count);

        targetTasks.Insert(index, task);

        task.ColumnId = target.Id;

        for (var i = 0; i < targetTasks.Count; i++)
        {
            targetTasks[i].BoardPosition = i;
        }

        if (changesColumn)
        {
            var sourceTasks = await _tasks.GetActiveByColumnForUpdateAsync(
                source.Id,
                excludeTaskId: task.Id);

            for (var i = 0; i < sourceTasks.Count; i++)
            {
                sourceTasks[i].BoardPosition = i;
            }
        }

        // Update task completion status.
        task.CompletedAt = target.IsCompletionColumn
            ? (task.CompletedAt ?? DateTime.UtcNow)
            : null;

        task.LastModifiedAt = DateTime.UtcNow;

        // Record activity when the task changes column.
        if (changesColumn)
        {
            await _log.AddAsync(
                userId,
                board.ProjectId,
                task,
                ActivityActions.TaskMoved,
                $"Moved \"{task.Title}\" from \"{source.Name}\" to \"{target.Name}\"",
                oldValues: new
                {
                    ColumnId = source.Id,
                    Column = source.Name
                },
                newValues: new
                {
                    ColumnId = target.Id,
                    Column = target.Name
                });
        }

        try
        {
            await _uow.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Fail(
                "The board was changed by someone else. Reload the page.");
        }

        return ServiceResult.Ok();
    }

    public async Task<int> CreateDemoBoardAsync(string userId)
    {
        var ownerRole = await _uow.Repository<TeamRole>()
            .FirstOrDefaultAsync(r => r.Name == "Owner")
            ?? throw new InvalidOperationException(
                "Roles are not seeded yet.");

        var workspace = new Workspace
        {
            OwnerId = userId,
            Name = "Demo Workspace",
            Description = "Sample data"
        };

        var team = new Team
        {
            Workspace = workspace,
            Name = "Demo Team"
        };

        var membership = new TeamMembership
        {
            Team = team,
            UserId = userId,
            RoleId = ownerRole.Id
        };

        var project = new Project
        {
            Workspace = workspace,
            CreatedById = userId,
            Name = "Website Redesign",
            Description = "Sample project"
        };

        var teamProject = new TeamProject
        {
            Team = team,
            Project = project
        };

        var board = new Board
        {
            Project = project,
            Name = "Main board",
            DisplayOrder = 0
        };

        var columnNames = new[]
        {
            "Backlog",
            "In progress",
            "In review",
            "Done"
        };

        var columnList = columnNames
            .Select((name, i) => new BoardColumn
            {
                Board = board,
                Name = name,
                Position = i,
                IsCompletionColumn = i == columnNames.Length - 1
            })
            .ToList();

        var label = new Label
        {
            Project = project,
            Name = "UX",
            Color = "#5b4bff"
        };

        var titles = new (string Title, string Priority, int Column)[]
        {
            ("Audit analytics events", "Medium", 0),
            ("Draft release notes", "Low", 0),
            ("Finalize onboarding flow", "High", 1),
            ("Update design tokens", "Low", 1),
            ("Authentication screens", "High", 2),
            ("Navigation audit", "Medium", 3)
        };

        var positions = new int[columnNames.Length];

        var demoTasks = titles
            .Select(t => new TaskItem
            {
                Column = columnList[t.Column],
                CreatedById = userId,
                Title = t.Title,
                Priority = t.Priority,
                DueDate = DateTime.Today.AddDays(2 + t.Column),
                BoardPosition = positions[t.Column]++
            })
            .ToList();

        demoTasks[2].Labels.Add(
            new TaskLabel { Label = label });

        demoTasks[2].Assignees.Add(
            new TaskAssignee { UserId = userId });

        await _uow.Repository<Workspace>().AddAsync(workspace);
        await _uow.Repository<Team>().AddAsync(team);
        await _uow.Repository<TeamMembership>().AddAsync(membership);
        await _uow.Repository<Project>().AddAsync(project);
        await _uow.Repository<TeamProject>().AddAsync(teamProject);
        await _uow.Repository<Board>().AddAsync(board);

        foreach (var column in columnList)
        {
            await _uow.Repository<BoardColumn>().AddAsync(column);
        }

        await _uow.Repository<Label>().AddAsync(label);

        foreach (var task in demoTasks)
        {
            await _uow.Repository<TaskItem>().AddAsync(task);
        }

        await _uow.SaveChangesAsync();

        return board.Id;
    }
}