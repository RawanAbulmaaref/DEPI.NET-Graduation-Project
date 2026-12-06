
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class TaskService : ITaskService
{
    private static readonly string[] Priorities = { "Low", "Medium", "High", "Critical" };

    private readonly IUnitOfWork _uow;
    private readonly ITaskItemRepository _tasks;
    private readonly IBoardColumnRepository _columns;
    private readonly IBoardRepository _boards;
    private readonly IProjectRepository _projects;
    private readonly ILabelRepository _labels;
    private readonly ISprintRepository _sprints;
    private readonly IMilestoneRepository _milestones;
    private readonly ICustomFieldRepository _customFields;
    private readonly ICustomFieldAllowedValueRepository _allowedValues;
    private readonly ITaskCustomFieldValueRepository _fieldValues;
    private readonly ITaskAssigneeRepository _assignees;
    private readonly ITaskLabelRepository _taskLabels;
    private readonly IChecklistItemRepository _checklist;
    private readonly ITaskDependencyRepository _dependencies;
    private readonly ITeamProjectRepository _teamProjects;
    private readonly ITeamMembershipRepository _memberships;
    private readonly IApplicationUserRepository _users;
    private readonly ActivityLogWriter _log;

    public TaskService(
        IUnitOfWork uow,
        ITaskItemRepository tasks,
        IBoardColumnRepository columns,
        IBoardRepository boards,
        IProjectRepository projects,
        ILabelRepository labels,
        ISprintRepository sprints,
        IMilestoneRepository milestones,
        ICustomFieldRepository customFields,
        ICustomFieldAllowedValueRepository allowedValues,
        ITaskCustomFieldValueRepository fieldValues,
        ITaskAssigneeRepository assignees,
        ITaskLabelRepository taskLabels,
        IChecklistItemRepository checklist,
        ITaskDependencyRepository dependencies,
        ITeamProjectRepository teamProjects,
        ITeamMembershipRepository memberships,
        IApplicationUserRepository users)
    {
        _uow = uow;
        _tasks = tasks;
        _columns = columns;
        _boards = boards;
        _projects = projects;
        _labels = labels;
        _sprints = sprints;
        _milestones = milestones;
        _customFields = customFields;
        _allowedValues = allowedValues;
        _fieldValues = fieldValues;
        _assignees = assignees;
        _taskLabels = taskLabels;
        _checklist = checklist;
        _dependencies = dependencies;
        _teamProjects = teamProjects;
        _memberships = memberships;
        _users = users;
        _log = new ActivityLogWriter(uow);
    }

    // ===================== Reads =====================

    public async Task<int?> GetBoardIdByColumnAsync(int columnId)
        => (await _columns.GetByIdAsync(columnId))?.BoardId;

    public async Task<(
        Board Board,
        Project Project,
        IReadOnlyList<Label> Labels,
        IReadOnlyList<ApplicationUser> Users,
        IReadOnlyList<Sprint> Sprints,
        IReadOnlyList<Milestone> Milestones)?> GetFormOptionsAsync(int boardId, string userId)
    {
        var board = await _boards.GetWithColumnsAndSwimlanesAsync(boardId);
        if (board == null) return null;

        var project = await _projects.GetByIdAsync(board.ProjectId);
        if (project == null || !await _projects.CanAccessAsync(userId, project.Id))
            return null;

        var labels = await _labels.GetByProjectAsync(project.Id);
        var sprints = await _sprints.GetByProjectAsync(project.Id);
        var milestones = await _milestones.GetByProjectAsync(project.Id);
        var users = await GetAssignableUsersAsync(project.Id);

        return (board, project, labels, users, sprints, milestones);
    }

    public async Task<(
        TaskItem Task,
        IReadOnlyList<TaskDependency> Predecessors,
        IReadOnlyList<TaskDependency> Successors,
        IReadOnlyList<CustomField> Fields,
        IReadOnlyList<CustomFieldAllowedValue> AllowedValues)?> GetDetailsAsync(int taskId, string userId)
    {
        var task = await _tasks.GetDetailsAsync(taskId);
        if (task == null) return null;

        var projectId = task.Column.Board.ProjectId;
        if (!await _projects.CanAccessAsync(userId, projectId))
            return null;

        var predecessors = await _dependencies.GetPredecessorsAsync(taskId);
        var successors = await _dependencies.GetSuccessorsAsync(taskId);

        var fields = await _customFields.GetByProjectAsync(projectId);
        var allowedValues = new List<CustomFieldAllowedValue>();

        foreach (var field in fields)
            allowedValues.AddRange(await _allowedValues.GetByFieldAsync(field.Id));

        return (task, predecessors, successors, fields, allowedValues);
    }

    public async Task<TaskItem?> GetForEditAsync(int taskId, string userId)
    {
        var task = await _tasks.GetForUpdateAsync(taskId);
        if (task == null || task.IsArchived)
            return null;

        return await _projects.CanAccessAsync(userId, task.Column.Board.ProjectId)
            ? task
            : null;
    }

    public async Task<IReadOnlyList<(Project Project, Board Board, BoardColumn Column)>>
        GetMoveTargetsAsync(string userId)
    {
        var targets = new List<(Project Project, Board Board, BoardColumn Column)>();

        foreach (var project in await _projects.GetAccessibleByUserAsync(userId))
        {
            foreach (var boardSummary in await _boards.GetByProjectAsync(project.Id))
            {
                var board = await _boards.GetWithColumnsAsync(boardSummary.Id);
                if (board == null) continue;

                foreach (var column in board.Columns.OrderBy(c => c.Position))
                    targets.Add((project, board, column));
            }
        }

        return targets;
    }

    // ===================== Create / update / archive =====================

    public async Task<ServiceResult<int>> CreateAsync(
        TaskItem draft,
        IEnumerable<int> labelIds,
        IEnumerable<string> assigneeIds,
        string userId)
    {
        var column = await _columns.GetByIdAsync(draft.ColumnId);
        if (column == null)
            return ServiceResult<int>.Fail("Column not found.");

        var board = await _boards.GetByIdAsync(column.BoardId);
        if (board == null || !await _projects.CanAccessAsync(userId, board.ProjectId))
            return ServiceResult<int>.Fail("You do not have access to this board.");

        var projectId = board.ProjectId;

        var invalid = await ValidateSprintAndMilestoneAsync(
            draft.SprintId,
            draft.MilestoneId,
            projectId);

        if (invalid != null)
            return ServiceResult<int>.Fail(invalid);

        var swimlaneError = await ValidateSwimlaneAsync(draft.SwimlaneId, board.Id);
        if (swimlaneError != null)
            return ServiceResult<int>.Fail(swimlaneError);

        // A fresh entity: only the editable fields are taken from the draft.
        var task = new TaskItem
        {
            ColumnId = column.Id,
            CreatedById = userId,
            Title = draft.Title.Trim(),
            Description = draft.Description,
            Priority = NormalizePriority(draft.Priority),
            StartDate = draft.StartDate,
            DueDate = draft.DueDate,
            EstimatedHours = draft.EstimatedHours,
            SprintId = draft.SprintId,
            MilestoneId = draft.MilestoneId,
            SwimlaneId = draft.SwimlaneId,
            BoardPosition = await _tasks.GetNextBoardPositionAsync(column.Id),
            CompletedAt = column.IsCompletionColumn ? DateTime.UtcNow : null
        };

        foreach (var label in (await _labels.GetByIdsAsync(labelIds.ToList()))
                     .Where(l => l.ProjectId == projectId))
        {
            task.Labels.Add(new TaskLabel { LabelId = label.Id });
        }

        foreach (var user in await _users.GetByIdsAsync(assigneeIds.Distinct().ToList()))
        {
            task.Assignees.Add(new TaskAssignee { UserId = user.Id });
        }

        await _tasks.AddAsync(task);

        await _log.AddAsync(
            userId,
            projectId,
            task,
            ActivityActions.TaskCreated,
            $"Created task \"{task.Title}\"");

        await _uow.SaveChangesAsync();

        return ServiceResult<int>.Ok(task.Id);
    }

    public async Task<ServiceResult> UpdateAsync(
        TaskItem draft,
        IEnumerable<int> labelIds,
        IEnumerable<string> assigneeIds,
        string? rowVersion,
        string userId)
    {
        var task = await _tasks.GetForUpdateAsync(draft.Id);
        if (task == null || task.IsArchived)
            return ServiceResult.Fail("Task not found.");

        var projectId = task.Column.Board.ProjectId;
        var boardId = task.Column.BoardId;

        if (!await _projects.CanAccessAsync(userId, projectId))
            return ServiceResult.Fail("You do not have access to this task.");

        // Concurrent edit detection.
        if (rowVersion == null || Convert.ToBase64String(task.RowVersion) != rowVersion)
        {
            return ServiceResult.Fail(
                "This task was changed by someone else while you were editing. Reload it and try again.");
        }

        var invalid = await ValidateSprintAndMilestoneAsync(
            draft.SprintId,
            draft.MilestoneId,
            projectId);

        if (invalid != null)
            return ServiceResult.Fail(invalid);

        var swimlaneError = await ValidateSwimlaneAsync(draft.SwimlaneId, boardId);
        if (swimlaneError != null)
            return ServiceResult.Fail(swimlaneError);

        var before = new
        {
            task.Title,
            task.Priority,
            task.DueDate,
            task.EstimatedHours,
            task.SprintId,
            task.MilestoneId,
            task.SwimlaneId
        };

        task.Title = draft.Title.Trim();
        task.Description = draft.Description;
        task.Priority = NormalizePriority(draft.Priority);
        task.StartDate = draft.StartDate;
        task.DueDate = draft.DueDate;
        task.EstimatedHours = draft.EstimatedHours;
        task.SprintId = draft.SprintId;
        task.MilestoneId = draft.MilestoneId;
        task.SwimlaneId = draft.SwimlaneId;
        task.LastModifiedAt = DateTime.UtcNow;

        // Assignees
        var wantedAssignees = (await _users.GetByIdsAsync(assigneeIds.Distinct().ToList()))
            .Select(u => u.Id)
            .ToHashSet();

        foreach (var old in task.Assignees
                     .Where(a => !wantedAssignees.Contains(a.UserId))
                     .ToList())
        {
            _assignees.Remove(old);
        }

        foreach (var userIdToAdd in wantedAssignees
                     .Where(id => task.Assignees.All(a => a.UserId != id)))
        {
            task.Assignees.Add(new TaskAssignee { UserId = userIdToAdd });
        }

        // Labels: only labels belonging to this project.
        var wantedLabels = (await _labels.GetByIdsAsync(labelIds.ToList()))
            .Where(l => l.ProjectId == projectId)
            .Select(l => l.Id)
            .ToHashSet();

        foreach (var old in task.Labels
                     .Where(l => !wantedLabels.Contains(l.LabelId))
                     .ToList())
        {
            _taskLabels.Remove(old);
        }

        foreach (var labelId in wantedLabels
                     .Where(id => task.Labels.All(l => l.LabelId != id)))
        {
            task.Labels.Add(new TaskLabel { LabelId = labelId });
        }

        var after = new
        {
            task.Title,
            task.Priority,
            task.DueDate,
            task.EstimatedHours,
            task.SprintId,
            task.MilestoneId,
            task.SwimlaneId
        };

        if (TaskHelpers.ToJson(before) != TaskHelpers.ToJson(after))
        {
            await _log.AddAsync(
                userId,
                projectId,
                task,
                ActivityActions.TaskUpdated,
                $"Updated task \"{task.Title}\"",
                before,
                after);
        }

        return await SaveAsync(
            "This task was changed by someone else. Reload it and try again.");
    }

    public async Task<ServiceResult> ArchiveAsync(int taskId, string userId)
    {
        var task = await _tasks.GetByIdAsync(taskId);
        if (task == null)
            return ServiceResult.Fail("Task not found.");

        var projectId = await TaskHelpers.GetProjectIdAsync(_columns, _boards, task.ColumnId);

        if (projectId == null || !await _projects.CanAccessAsync(userId, projectId.Value))
            return ServiceResult.Fail("You do not have access to this task.");

        if (task.IsArchived)
            return ServiceResult.Ok();

        task.IsArchived = true;
        task.ArchivedAt = DateTime.UtcNow;
        task.LastModifiedAt = DateTime.UtcNow;

        // An archived task must disappear from the Gantt dependencies.
        await _dependencies.RemoveAllByTaskAsync(task.Id);

        await _log.AddAsync(
            userId,
            projectId,
            task,
            ActivityActions.TaskArchived,
            $"Archived task \"{task.Title}\"");

        return await SaveAsync(
            "This task was changed by someone else. Reload it and try again.");
    }

    public async Task<ServiceResult<int>> CopyAsync(int taskId, string userId)
    {
        var source = await _tasks.GetDetailsAsync(taskId);
        if (source == null || source.IsArchived)
            return ServiceResult<int>.Fail("Task not found.");

        var projectId = source.Column.Board.ProjectId;

        if (!await _projects.CanAccessAsync(userId, projectId))
            return ServiceResult<int>.Fail("You do not have access to this task.");

        var title = $"{source.Title} (copy)";

        var copy = new TaskItem
        {
            ColumnId = source.ColumnId,
            CreatedById = userId,
            Title = title.Length > 200 ? title[..200] : title,
            Description = source.Description,
            Priority = source.Priority,
            StartDate = source.StartDate,
            DueDate = source.DueDate,
            EstimatedHours = source.EstimatedHours,
            SprintId = source.SprintId,
            MilestoneId = source.MilestoneId,
            SwimlaneId = source.SwimlaneId,
            TaskTemplateId = source.TaskTemplateId,
            BoardPosition = await _tasks.GetNextBoardPositionAsync(source.ColumnId),
            CompletedAt = source.Column.IsCompletionColumn ? DateTime.UtcNow : null
        };

        foreach (var label in source.Labels)
            copy.Labels.Add(new TaskLabel { LabelId = label.LabelId });

        foreach (var assignee in source.Assignees)
            copy.Assignees.Add(new TaskAssignee { UserId = assignee.UserId });

        foreach (var item in source.ChecklistItems.OrderBy(i => i.Position))
        {
            copy.ChecklistItems.Add(new ChecklistItem
            {
                Title = item.Title,
                Position = item.Position,
                IsCompleted = false
            });
        }

        foreach (var value in source.CustomFieldValues)
        {
            copy.CustomFieldValues.Add(new TaskCustomFieldValue
            {
                CustomFieldId = value.CustomFieldId,
                Value = value.Value
            });
        }

        await _tasks.AddAsync(copy);

        await _log.AddAsync(
            userId,
            projectId,
            copy,
            ActivityActions.TaskCopied,
            $"Copied task \"{source.Title}\"",
            newValues: new { SourceTaskId = source.Id });

        await _uow.SaveChangesAsync();

        return ServiceResult<int>.Ok(copy.Id);
    }

    public async Task<ServiceResult> MoveToProjectAsync(
        int taskId,
        int targetColumnId,
        string userId)
    {
        var task = await _tasks.GetForUpdateAsync(taskId);
        if (task == null || task.IsArchived)
            return ServiceResult.Fail("Task not found.");

        var sourceProjectId = task.Column.Board.ProjectId;
        var sourceBoardId = task.Column.BoardId;

        if (!await _projects.CanAccessAsync(userId, sourceProjectId))
            return ServiceResult.Fail("You do not have access to this task.");

        var target = await _columns.GetByIdAsync(targetColumnId);
        if (target == null)
            return ServiceResult.Fail("Target column not found.");

        var targetBoard = await _boards.GetByIdAsync(target.BoardId);

        if (targetBoard == null || !await _projects.CanAccessAsync(userId, targetBoard.ProjectId))
            return ServiceResult.Fail("You do not have access to the target board.");

        if (task.ColumnId == target.Id)
            return ServiceResult.Fail("The task is already in this column.");

        if (target.WipLimit.HasValue &&
            await _columns.GetActiveTaskCountAsync(target.Id) >= target.WipLimit.Value)
        {
            return ServiceResult.Fail(
                $"WIP limit reached for \"{target.Name}\" ({target.WipLimit}).");
        }

        var oldColumnId = task.ColumnId;
        var changesProject = sourceProjectId != targetBoard.ProjectId;
        var changesBoard = sourceBoardId != targetBoard.Id;

        if (changesProject)
        {
            // These belong to the old project.
            await _taskLabels.RemoveAllByTaskAsync(task.Id);
            await _fieldValues.RemoveAllByTaskAsync(task.Id);
            await _dependencies.RemoveAllByTaskAsync(task.Id);

            task.SprintId = null;
            task.MilestoneId = null;
        }

        // A swimlane belongs to a specific board.
        // Clear it whenever the task moves to a different board.
        if (changesBoard)
            task.SwimlaneId = null;

        task.ColumnId = target.Id;
        task.BoardPosition = await _tasks.GetNextBoardPositionAsync(target.Id);
        task.CompletedAt = target.IsCompletionColumn
            ? (task.CompletedAt ?? DateTime.UtcNow)
            : null;

        task.LastModifiedAt = DateTime.UtcNow;

        // Close the gap left in the old column.
        var oldColumnTasks = await _tasks.GetActiveByColumnForUpdateAsync(
            oldColumnId,
            excludeTaskId: task.Id);

        for (var i = 0; i < oldColumnTasks.Count; i++)
            oldColumnTasks[i].BoardPosition = i;

        await _log.AddAsync(
            userId,
            targetBoard.ProjectId,
            task,
            ActivityActions.TaskMovedToProject,
            $"Moved \"{task.Title}\" to another board",
            oldValues: new
            {
                ProjectId = sourceProjectId,
                BoardId = sourceBoardId,
                ColumnId = oldColumnId
            },
            newValues: new
            {
                ProjectId = targetBoard.ProjectId,
                BoardId = targetBoard.Id,
                ColumnId = target.Id
            });

        return await SaveAsync(
            "This task was changed by someone else. Reload it and try again.");
    }

    // ===================== Checklist =====================

    public async Task<ServiceResult> AddChecklistItemAsync(
        int taskId,
        string title,
        string userId)
    {
        if (string.IsNullOrWhiteSpace(title))
            return ServiceResult.Fail("Title is required.");

        if (title.Trim().Length > 200)
            return ServiceResult.Fail("Title is too long (200 characters max).");

        var task = await _tasks.GetByIdAsync(taskId);
        if (task == null || task.IsArchived)
            return ServiceResult.Fail("Task not found.");

        var projectId = await TaskHelpers.GetProjectIdAsync(_columns, _boards, task.ColumnId);

        if (projectId == null || !await _projects.CanAccessAsync(userId, projectId.Value))
            return ServiceResult.Fail("You do not have access to this task.");

        await _checklist.AddAsync(new ChecklistItem
        {
            TaskId = taskId,
            Title = title.Trim(),
            Position = await _checklist.GetNextPositionAsync(taskId)
        });

        await _log.AddAsync(
            userId,
            projectId,
            task,
            ActivityActions.ChecklistItemAdded,
            $"Added checklist item \"{title.Trim()}\" to \"{task.Title}\"");

        await _uow.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> ToggleChecklistItemAsync(int itemId, string userId)
    {
        var item = await _checklist.GetByIdAsync(itemId);
        if (item == null)
            return ServiceResult.Fail("Item not found.");

        var task = await _tasks.GetByIdAsync(item.TaskId);
        if (task == null || task.IsArchived)
            return ServiceResult.Fail("Task not found.");

        var projectId = await TaskHelpers.GetProjectIdAsync(_columns, _boards, task.ColumnId);

        if (projectId == null || !await _projects.CanAccessAsync(userId, projectId.Value))
            return ServiceResult.Fail("You do not have access to this task.");

        // The task row is not touched, so its RowVersion stays valid.
        item.IsCompleted = !item.IsCompleted;
        item.CompletedAt = item.IsCompleted ? DateTime.UtcNow : null;

        await _uow.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    // ===================== Custom field values =====================

    public async Task<ServiceResult> SetCustomFieldValueAsync(
        int taskId,
        int customFieldId,
        string? value,
        string userId)
    {
        var task = await _tasks.GetByIdAsync(taskId);
        if (task == null || task.IsArchived)
            return ServiceResult.Fail("Task not found.");

        var projectId = await TaskHelpers.GetProjectIdAsync(_columns, _boards, task.ColumnId);

        if (projectId == null || !await _projects.CanAccessAsync(userId, projectId.Value))
            return ServiceResult.Fail("You do not have access to this task.");

        var field = await _customFields.GetByIdAsync(customFieldId);

        if (field == null || field.ProjectId != projectId)
            return ServiceResult.Fail("Custom field not found in this project.");

        var existing = await _fieldValues.GetByIdAsync(taskId, customFieldId);
        var oldValue = existing?.Value;

        value = string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        if (value == null)
        {
            if (existing != null)
                _fieldValues.Remove(existing);
        }
        else
        {
            var error = await ValidateCustomFieldValueAsync(field, value);
            if (error != null)
                return ServiceResult.Fail(error);

            if (existing == null)
            {
                await _fieldValues.AddAsync(new TaskCustomFieldValue
                {
                    TaskId = taskId,
                    CustomFieldId = customFieldId,
                    Value = value
                });
            }
            else
            {
                existing.Value = value;
            }
        }

        await _log.AddAsync(
            userId,
            projectId,
            task,
            ActivityActions.CustomFieldChanged,
            $"Changed \"{field.Name}\" on \"{task.Title}\"",
            oldValues: new { Value = oldValue },
            newValues: new { Value = value });

        await _uow.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    // ===================== Private helpers =====================

    private async Task<ServiceResult> SaveAsync(string concurrencyMessage)
    {
        try
        {
            await _uow.SaveChangesAsync();
            return ServiceResult.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Fail(concurrencyMessage);
        }
    }

    private async Task<string?> ValidateSprintAndMilestoneAsync(
        int? sprintId,
        int? milestoneId,
        int projectId)
    {
        if (sprintId != null)
        {
            var sprint = await _sprints.GetByIdAsync(sprintId.Value);

            if (sprint == null || sprint.ProjectId != projectId)
                return "The selected sprint does not belong to this project.";
        }

        if (milestoneId != null)
        {
            var milestone = await _milestones.GetByIdAsync(milestoneId.Value);

            if (milestone == null || milestone.ProjectId != projectId)
                return "The selected milestone does not belong to this project.";
        }

        return null;
    }

    private async Task<string?> ValidateSwimlaneAsync(int? swimlaneId, int boardId)
    {
        if (!swimlaneId.HasValue)
            return null;

        var swimlane = await _uow.Repository<Swimlane>()
            .GetByIdAsync(swimlaneId.Value);

        if (swimlane == null || swimlane.BoardId != boardId)
            return "The selected swimlane does not belong to this board.";

        return null;
    }

    // If the field has allowed values, the value must be one of them.
    // Otherwise it is checked against the data type.
    private async Task<string?> ValidateCustomFieldValueAsync(
        CustomField field,
        string value)
    {
        var allowed = await _allowedValues.GetByFieldAsync(field.Id);

        if (allowed.Count > 0)
        {
            return allowed.Any(a => a.Value == value)
                ? null
                : $"\"{value}\" is not an allowed value for \"{field.Name}\".";
        }

        switch (field.DataType.Trim().ToLowerInvariant())
        {
            case "number":
                return decimal.TryParse(
                    value,
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out _)
                    ? null
                    : $"\"{field.Name}\" must be a number.";

            case "date":
                return DateTime.TryParse(
                    value,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out _)
                    ? null
                    : $"\"{field.Name}\" must be a date.";

            default:
                return value.Length <= 500
                    ? null
                    : $"\"{field.Name}\" is too long (500 characters max).";
        }
    }

    private async Task<List<ApplicationUser>> GetAssignableUsersAsync(int projectId)
    {
        // Assignable people = active members of the teams that work on this project.
        var memberships = new List<TeamMembership>();

        foreach (var teamProject in await _teamProjects.GetByProjectAsync(projectId))
        {
            memberships.AddRange(
                await _memberships.GetByTeamAsync(teamProject.TeamId));
        }

        var users = memberships
            .Where(m => m.Status == "Active")
            .Select(m => m.User)
            .GroupBy(u => u.Id)
            .Select(g => g.First())
            .ToList();

        if (users.Count == 0)
        {
            // TODO: remove this fallback once teams are linked to projects in the UI.
            users = (await _users.GetByAccountStatusAsync("Active")).ToList();
        }

        return users;
    }

    private static string NormalizePriority(string priority) =>
        Priorities.FirstOrDefault(
            p => p.Equals(priority, StringComparison.OrdinalIgnoreCase))
        ?? "Medium";
}
