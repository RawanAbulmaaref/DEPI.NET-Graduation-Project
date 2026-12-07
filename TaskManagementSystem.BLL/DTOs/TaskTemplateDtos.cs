
namespace TaskManagementSystem.BLL.DTOs;

public class TaskTemplateDto
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? DefaultTitle { get; set; }
    public string? DefaultDescription { get; set; }
    public string? DefaultPriority { get; set; }
    public double? DefaultEstimatedHours { get; set; }
    public string? RecurrenceType { get; set; }
    public int? RecurrenceInterval { get; set; }
    public List<string> ChecklistItems { get; set; } = new();
}

public class TaskTemplateFormDto
{
    public int ProjectId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? DefaultTitle { get; set; }

    public string? DefaultDescription { get; set; }

    public string? DefaultPriority { get; set; } = "Medium";

    public double? DefaultEstimatedHours { get; set; }

    public string? RecurrenceType { get; set; }

    public int? RecurrenceInterval { get; set; }

    // One checklist item per line
    public string? ChecklistItemsText { get; set; }
}
