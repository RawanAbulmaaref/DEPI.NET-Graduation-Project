
using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Interfaces;

public interface IGlobalSearchService
{
    Task<IReadOnlyList<GlobalSearchDto>> SearchAsync(
        string userId,
        string? keyword,
        int? workspaceId = null);
}
