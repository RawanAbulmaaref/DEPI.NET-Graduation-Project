
using TaskManagementSystem.BLL.DTOs;

namespace TaskMangementSystem.PL.ViewModels;

public class ProjectTeamViewModel
{
    public int ProjectId { get; set; }
    public int WorkspaceId { get; set; }
    public string ProjectName { get; set; } = string.Empty;

    public IReadOnlyList<ProjectTeamDto> AssignedTeams { get; set; }
        = new List<ProjectTeamDto>();

    public IReadOnlyList<AvailableTeamDto> AvailableTeams { get; set; }
        = new List<AvailableTeamDto>();
}
