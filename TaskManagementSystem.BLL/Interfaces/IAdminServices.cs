using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Interfaces;

// All of these are for the SystemAdmin only. The controller is protected by the SystemAdmin role.
public interface IAdminService
{
    Task<AdminOverviewDto> GetOverviewAsync();
    Task<PagedResult<AdminUserDto>> GetUsersAsync(string? search, int page, int pageSize = 20);
    Task<ServiceResult> SetUserActiveAsync(string userId, string actorId, bool active);
}

public interface ISystemSettingService
{
    Task<IReadOnlyList<SystemSettingDto>> GetAllAsync();

    // Creates the setting, or updates it when the name already exists
    Task<ServiceResult> SaveAsync(string name, string value, string? description);
    Task<ServiceResult> DeleteAsync(int id);
}

public interface IRoleAdminService
{
    Task<RoleMatrixDto> GetMatrixAsync();

    // Replaces the permissions of one role with the given set. The Owner role is locked.
    Task<ServiceResult> SaveRolePermissionsAsync(int roleId, IEnumerable<int> permissionIds);
}
