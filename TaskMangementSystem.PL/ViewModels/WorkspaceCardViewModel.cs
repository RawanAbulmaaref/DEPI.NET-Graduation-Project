namespace TaskMangementSystem.PL.ViewModels
{
    // The workspace box at the top of the sidebar
    public class WorkspaceCardViewModel
    {
        public bool HasWorkspace { get; set; }
        public string Name { get; set; } = "No workspace";
        public string RoleName { get; set; } = string.Empty;
        public string Initial { get; set; } = "?";
    }
}
