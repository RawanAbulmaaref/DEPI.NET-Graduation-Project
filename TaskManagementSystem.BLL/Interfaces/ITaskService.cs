using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Interfaces;

// Every method takes the current user id: it is used for the project access check and the activity log.
// Reads return entities (the PL maps them to ViewModels). Writes receive a "draft" TaskItem filled from the form:
// the service only reads its editable fields and never saves the draft itself.
public interface ITaskService
{
    Task<int?> GetBoardIdByColumnAsync(int columnId);

    // Everything the create/edit form needs. Board comes with its Columns. Null when there is no access.
    Task<(Board Board, Project Project, IReadOnlyList<Label> Labels, IReadOnlyList<ApplicationUser> Users,
        IReadOnlyList<Sprint> Sprints, IReadOnlyList<Milestone> Milestones)?> GetFormOptionsAsync(int boardId, string userId);

    // The task with all its relations, its dependencies and the project's custom fields (+ their allowed values)
    Task<(TaskItem Task, IReadOnlyList<TaskDependency> Predecessors, IReadOnlyList<TaskDependency> Successors,
        IReadOnlyList<CustomField> Fields, IReadOnlyList<CustomFieldAllowedValue> AllowedValues)?> GetDetailsAsync(int taskId, string userId);

    // Task with Assignees and Labels loaded, for the edit form (null when missing, archived or no access)
    Task<TaskItem?> GetForEditAsync(int taskId, string userId);

    // Every column of every board the user can access, for the "move to another project" picker
    Task<IReadOnlyList<(Project Project, Board Board, BoardColumn Column)>> GetMoveTargetsAsync(string userId);

    // draft: ColumnId, Title, Description, Priority, StartDate, DueDate, EstimatedHours, SprintId, MilestoneId
    Task<ServiceResult<int>> CreateAsync(TaskItem draft, IEnumerable<int> labelIds, IEnumerable<string> assigneeIds, string userId);

    // draft.Id identifies the task. rowVersion is the Base64 row version the form was loaded with.
    Task<ServiceResult> UpdateAsync(TaskItem draft, IEnumerable<int> labelIds, IEnumerable<string> assigneeIds, string? rowVersion, string userId);

    Task<ServiceResult> ArchiveAsync(int taskId, string userId);
    Task<ServiceResult<int>> CopyAsync(int taskId, string userId);

    // Moves the task to a column of another board/project. Labels, custom field values, sprint,
    // milestone and dependencies belong to the old project, so they are cleared when the project changes.
    Task<ServiceResult> MoveToProjectAsync(int taskId, int targetColumnId, string userId);

    Task<ServiceResult> AddChecklistItemAsync(int taskId, string title, string userId);
    Task<ServiceResult> ToggleChecklistItemAsync(int itemId, string userId);

    // Empty value removes the field value from the task
    Task<ServiceResult> SetCustomFieldValueAsync(int taskId, int customFieldId, string? value, string userId);
}
