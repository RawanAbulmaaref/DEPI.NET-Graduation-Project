namespace TaskManagementSystem.BLL.DTOs;

public class ProjectOptionDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

// Dropdown data for the automation rule form of one project
public class AutomationRuleOptionsDto
{
    public List<LabelOptionDto> Labels { get; set; } = new();
    public List<ColumnOptionDto> Columns { get; set; } = new();
    public List<ProjectOptionDto> Webhooks { get; set; } = new();
    public List<UserOptionDto> Users { get; set; } = new();
}

public class LabelOptionDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = "#000000";
}

public class ColumnOptionDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string BoardName { get; set; } = string.Empty;
}

public class UserOptionDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
