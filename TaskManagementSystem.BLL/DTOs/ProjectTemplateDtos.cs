
namespace TaskManagementSystem.BLL.DTOs;

public class ProjectTemplateDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public List<ProjectTemplateColumnDto> Columns { get; set; } = new();
}

public class ProjectTemplateColumnDto
{
    public string Name { get; set; } = string.Empty;
    public int Position { get; set; }
}

public class CreateProjectFromTemplateDto
{
    public int TemplateId { get; set; }
    public int WorkspaceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateOnly? PlannedStartDate { get; set; }
    public DateOnly? PlannedEndDate { get; set; }
}
