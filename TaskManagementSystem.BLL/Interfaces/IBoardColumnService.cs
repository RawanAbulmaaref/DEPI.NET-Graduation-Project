
using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Interfaces;

public interface IBoardColumnService
{
    Task<IReadOnlyList<BoardColumnDto>> GetByBoardAsync(
        string userId,
        int boardId);

    Task<ServiceResult> CreateAsync(
        string userId,
        BoardColumnFormDto form);

    Task<ServiceResult> UpdateAsync(
        string userId,
        int columnId,
        BoardColumnFormDto form);

    Task<ServiceResult> DeleteAsync(
        string userId,
        int columnId);
}
