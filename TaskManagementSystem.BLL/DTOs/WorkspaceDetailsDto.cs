namespace TaskManagementSystem.BLL.DTOs;

public class WorkspaceDetailsDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }

    public string OwnerId { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string OwnerEmail { get; set; } = string.Empty;

    // The signed-in user's role in this workspace
    public string RoleName { get; set; } = string.Empty;
    public bool IsOwner { get; set; }
}
