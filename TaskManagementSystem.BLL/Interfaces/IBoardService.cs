using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Interfaces;

public interface IBoardService
{
    Task<int?> GetDefaultBoardIdAsync(string userId);

    Task<int?> GetFirstBoardIdForProjectAsync(
        int projectId,
        string userId);

    Task<(Board Board, Project Project, IReadOnlyList<TaskItem> Tasks)?> GetBoardAsync(
        int boardId,
        string userId);

    Task<ServiceResult> MoveTaskAsync(
        int taskId,
        int targetColumnId,
        int newPosition,
        string userId);

    Task<int> CreateDemoBoardAsync(string userId);
}