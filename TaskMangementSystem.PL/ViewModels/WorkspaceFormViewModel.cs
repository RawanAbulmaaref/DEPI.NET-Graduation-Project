using System.ComponentModel.DataAnnotations;

namespace TaskMangementSystem.PL.ViewModels
{
    // Used by Create workspace and by the General information form in Settings
    public class WorkspaceFormViewModel
    {
        [Required(ErrorMessage = "Workspace name is required.")]
        [StringLength(200, ErrorMessage = "Name can be up to 200 characters.")]
        [Display(Name = "Workspace name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(1000, ErrorMessage = "Description can be up to 1000 characters.")]
        public string? Description { get; set; }
    }
}
