namespace TaskManagementSystem.BLL.Interfaces;

public interface IPermissionChecker
{
    // teamId / workspaceId = where the action happens (optional)
    Task<bool> HasPermissionAsync(string userId, string permissionName,
                                  int? teamId = null, int? workspaceId = null);
}