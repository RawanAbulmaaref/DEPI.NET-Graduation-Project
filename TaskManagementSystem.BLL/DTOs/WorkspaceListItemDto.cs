namespace TaskManagementSystem.BLL.DTOs;

// One row in the "Choose a workspace" screen
public class WorkspaceListItemDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int MemberCount { get; set; }

    // The signed-in user's role in this workspace: Owner, Admin, Member or Viewer
    public string RoleName { get; set; } = string.Empty;
    public bool IsOwner { get; set; }
}
