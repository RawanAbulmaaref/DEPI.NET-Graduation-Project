using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Interfaces;

public interface IBoardService
{
    // First board of a project the user can access (null if there is none)
    Task<int?> GetDefaultBoardIdAsync(string userId);

    Task<int?> GetFirstBoardIdForProjectAsync(int projectId, string userId);

    Task<int?> GetFirstBoardIdForProjectAsync(int projectId, string userId);

    // The board (with its columns), its project and its active tasks.
    // Null when the board does not exist or the user has no access to its project.
    Task<(Board Board, Project Project, IReadOnlyList<TaskItem> Tasks)?> GetBoardAsync(int boardId, string userId);

    // Moves a task to a column (checks WIP limit) and logs it in the activity log in the same transaction
    Task<ServiceResult> MoveTaskAsync(int taskId, int targetColumnId, int newPosition, string userId);

    // Development helper: creates a workspace, team, project, board and sample tasks for the user
    Task<int> CreateDemoBoardAsync(string userId);
}
