using System.ComponentModel.DataAnnotations;
using TaskManagementSystem.BLL.DTOs;

namespace TaskMangementSystem.PL.ViewModels
{
    public class TeamFormViewModel
    {
        [Required(ErrorMessage = "Team name is required.")]
        [StringLength(200, ErrorMessage = "Name can be up to 200 characters.")]
        [Display(Name = "Team name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(1000, ErrorMessage = "Description can be up to 1000 characters.")]
        public string? Description { get; set; }
    }

    public class TeamIndexViewModel
    {
        public int WorkspaceId { get; set; }
        public string WorkspaceName { get; set; } = string.Empty;
        public bool CanCreate { get; set; }
        public IReadOnlyList<TeamListItemDto> Teams { get; set; } = new List<TeamListItemDto>();
    }

    public class TeamDetailsViewModel
    {
        public TeamDetailsDto Team { get; set; } = new();
        public IReadOnlyList<TeamMemberDto> Members { get; set; } = new List<TeamMemberDto>();
        public IReadOnlyList<TeamRoleDto> Roles { get; set; } = new List<TeamRoleDto>();
        public IReadOnlyList<InvitationDto> Invitations { get; set; } = new List<InvitationDto>();

        public string CurrentUserId { get; set; } = string.Empty;
        public string Tab { get; set; } = "members";

        // What the signed-in user may do in this team (decided by the permission system)
        public bool CanManageTeam { get; set; }
        public bool CanInvite { get; set; }
        public bool CanManageRoles { get; set; }

        // Used to hide roles / people the user is not allowed to touch (the service enforces it again)
        public int MyLevel { get; set; }
    }

    public class TeamSettingsViewModel
    {
        public TeamDetailsDto Team { get; set; } = new();
        public TeamFormViewModel Form { get; set; } = new();
    }
}
