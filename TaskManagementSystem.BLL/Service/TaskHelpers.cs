using System.Text.Json;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public static class ActivityActions
{
    public const string TaskCreated = "TaskCreated";
    public const string TaskUpdated = "TaskUpdated";
    public const string TaskMoved = "TaskMoved";
    public const string TaskArchived = "TaskArchived";
    public const string TaskCopied = "TaskCopied";
    public const string TaskMovedToProject = "TaskMovedToProject";
    public const string ChecklistItemAdded = "ChecklistItemAdded";
    public const string CustomFieldChanged = "CustomFieldChanged";
    public const string DependencyAdded = "DependencyAdded";
    public const string DependencyRemoved = "DependencyRemoved";
}

internal static class TaskHelpers
{
    public static string? ToJson(object? value) => value == null ? null : JsonSerializer.Serialize(value);

    // True if the user created the project or belongs to a team assigned to it
    public static async Task<bool> CanAccessAsync(this IProjectRepository projects, string userId, int projectId)
    {
        var accessible = await projects.GetAccessibleByUserAsync(userId);
        return accessible.Any(p => p.Id == projectId);
    }

    // column -> board -> project id
    public static async Task<int?> GetProjectIdAsync(
        IBoardColumnRepository columns, IBoardRepository boards, int columnId)
    {
        var column = await columns.GetByIdAsync(columnId);
        if (column == null) return null;

        var board = await boards.GetByIdAsync(column.BoardId);
        return board?.ProjectId;
    }
}

// Adds an activity log row to the SAME unit of work, so it is saved in the same transaction as the change itself
internal class ActivityLogWriter
{
    private readonly IUnitOfWork _uow;

    public ActivityLogWriter(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public Task AddAsync(string userId, int? projectId, TaskItem? task, string action, string description,
        object? oldValues = null, object? newValues = null)
    {
        var entry = new ActivityLogEntry
        {
            UserId = userId,
            ProjectId = projectId,
            ActionType = action,
            Description = description,
            EntityName = nameof(TaskItem),
            OldValues = TaskHelpers.ToJson(oldValues),
            NewValues = TaskHelpers.ToJson(newValues)
        };

        if (task != null)
        {
            entry.EntityId = task.Id != 0 ? task.Id : null;

            // A task that is not saved yet has no id: link it through the navigation so EF fills the id
            if (task.Id != 0) entry.TaskId = task.Id;
            else entry.Task = task;
        }

        return _uow.Repository<ActivityLogEntry>().AddAsync(entry);
    }
}
