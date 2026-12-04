using TaskManagementSystem.BLL.DTOs;

namespace TaskMangementSystem.PL.ViewModels
{
    public class WorkspaceSettingsViewModel
    {
        public WorkspaceDetailsDto Details { get; set; } = new();
        public WorkspaceFormViewModel Form { get; set; } = new();
    }
}
