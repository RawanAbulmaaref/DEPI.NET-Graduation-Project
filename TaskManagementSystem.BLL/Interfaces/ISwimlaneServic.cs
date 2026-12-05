
using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Interfaces;

public interface ISwimlaneService
{
    Task<IReadOnlyList<SwimlaneDto>> GetByBoardAsync(
        string userId,
        int boardId);

    Task<ServiceResult> CreateAsync(
        string userId,
        SwimlaneFormDto form);

    Task<ServiceResult> UpdateAsync(
        string userId,
        int swimlaneId,
        SwimlaneFormDto form);

    Task<ServiceResult> DeleteAsync(
        string userId,
        int swimlaneId);
}
