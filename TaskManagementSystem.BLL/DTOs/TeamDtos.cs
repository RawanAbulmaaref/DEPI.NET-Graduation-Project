namespace TaskManagementSystem.BLL.DTOs;

public class TeamListItemDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int MemberCount { get; set; }
    public int ProjectCount { get; set; }

    // The signed-in user's role in this team (empty when the user is only the workspace owner)
    public string MyRoleName { get; set; } = string.Empty;
}

public class TeamDetailsDto
{
    public int Id { get; set; }
    public int WorkspaceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public int MemberCount { get; set; }
    public int ProjectCount { get; set; }
    public string MyRoleName { get; set; } = string.Empty;
    public bool IsWorkspaceOwner { get; set; }
}

public class TeamMemberDto
{
    public string UserId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public int RoleLevel { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime JoinedAt { get; set; }
    public bool IsWorkspaceOwner { get; set; }
}

public class TeamRoleDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Level { get; set; }
    public string? Description { get; set; }
}

public class CreateTeamDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class UpdateTeamDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class WorkspaceMemberDto
{
    public string UserId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    // Owner for the workspace owner, otherwise the strongest team role the person has in this workspace
    public string RoleName { get; set; } = string.Empty;
    public bool IsOwner { get; set; }
    public List<string> Teams { get; set; } = new();
}
