namespace TaskManagementSystem.BLL.DTOs;

public class AdminOverviewDto
{
    public int UserCount { get; set; }
    public int ActiveUserCount { get; set; }
    public int WorkspaceCount { get; set; }
    public int TeamCount { get; set; }
    public int ProjectCount { get; set; }
    public List<AdminUserDto> RecentUsers { get; set; } = new();
}

public class AdminUserDto
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string AccountStatus { get; set; } = string.Empty;
    public DateTime RegisteredAt { get; set; }
}

public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public class SystemSettingDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime LastModifiedAt { get; set; }
}

public class PermissionDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

// Permissions grouped by the part before the dot: Workspace, Team, Project...
public class PermissionGroupDto
{
    public string Name { get; set; } = string.Empty;
    public List<PermissionDto> Permissions { get; set; } = new();
}

public class RoleMatrixDto
{
    public List<TeamRoleDto> Roles { get; set; } = new();
    public List<PermissionGroupDto> Groups { get; set; } = new();

    // roleId -> ids of the permissions that role has
    public Dictionary<int, HashSet<int>> Granted { get; set; } = new();
}
