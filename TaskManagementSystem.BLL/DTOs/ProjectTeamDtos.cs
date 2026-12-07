
namespace TaskManagementSystem.BLL.DTOs;

public class ProjectTeamDto
{
    public int TeamId { get; set; }
    public int ProjectId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public string? TeamDescription { get; set; }
}

public class AvailableTeamDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}
