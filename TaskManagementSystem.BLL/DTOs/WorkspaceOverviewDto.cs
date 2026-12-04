namespace TaskManagementSystem.BLL.DTOs;

public class WorkspaceOverviewDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public bool IsOwner { get; set; }

    public int ProjectCount { get; set; }
    public int ArchivedProjectCount { get; set; }
    public int TeamCount { get; set; }
    public int MemberCount { get; set; }
    public int TasksCompletedThisMonth { get; set; }

    public List<ProjectSummaryDto> ActiveProjects { get; set; } = new();
}

public class ProjectSummaryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int TeamCount { get; set; }
    public DateTime CreatedAt { get; set; }
}
