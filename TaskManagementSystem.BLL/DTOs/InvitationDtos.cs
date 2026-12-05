namespace TaskManagementSystem.BLL.DTOs;

public class SendInvitationDto
{
    public int TeamId { get; set; }
    public string Email { get; set; } = string.Empty;
    public int RoleId { get; set; }
}

public class InvitationDto
{
    public int Id { get; set; }
    public int TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public string WorkspaceName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public string SentByName { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class AcceptedInvitationDto
{
    public int TeamId { get; set; }
    public int WorkspaceId { get; set; }
}
