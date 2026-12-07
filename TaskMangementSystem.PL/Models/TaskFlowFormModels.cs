using System.ComponentModel.DataAnnotations;

namespace TaskMangementSystem.PL.Models;

// The forms her screens post back. Kept next to the views they belong to.

public class TimeEntryFormModel
{
    [Required(ErrorMessage = "Choose the task you worked on.")]
    [Range(1, int.MaxValue, ErrorMessage = "Choose the task you worked on.")]
    public int TaskId { get; set; }

    [Required(ErrorMessage = "Enter when you started.")]
    public DateTime StartedAt { get; set; }

    [Required(ErrorMessage = "Enter when you finished.")]
    public DateTime EndedAt { get; set; }

    [StringLength(500, ErrorMessage = "The note cannot be longer than 500 characters.")]
    public string? WorkNote { get; set; }
}

public class MilestoneFormModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choose the project.")]
    public int ProjectId { get; set; }

    [Required(ErrorMessage = "Give the milestone a name.")]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose the milestone date.")]
    [DataType(DataType.Date)]
    public DateOnly MilestoneDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);

    [StringLength(1000)]
    public string? Description { get; set; }

    public string Status { get; set; } = "Pending";
}

public class SprintFormModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choose the project.")]
    public int ProjectId { get; set; }

    [Required(ErrorMessage = "Give the sprint a name.")]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose the start date.")]
    [DataType(DataType.Date)]
    public DateOnly StartDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);

    [Required(ErrorMessage = "Choose the end date.")]
    [DataType(DataType.Date)]
    public DateOnly EndDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(13);

    [StringLength(1000)]
    public string? Goal { get; set; }
}

public class AutomationRuleFormModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choose the project.")]
    public int ProjectId { get; set; }

    [Required(ErrorMessage = "Give the rule a name.")]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose when the rule should run.")]
    public string TriggerType { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose what the rule should do.")]
    public string ActionType { get; set; } = string.Empty;

    [Range(1, 43200, ErrorMessage = "Enter between 1 and 43200 minutes.")]
    public int? DueDateLeadMinutes { get; set; }

    public string? AutoAssignUserId { get; set; }

    public int? WebhookId { get; set; }

    public bool IsEnabled { get; set; } = true;

    public List<int> LabelIds { get; set; } = new();

    public List<int> ColumnIds { get; set; } = new();
}

public class WebhookFormModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choose the project.")]
    public int ProjectId { get; set; }

    [Required(ErrorMessage = "Give the webhook a name.")]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the endpoint URL.")]
    [Url(ErrorMessage = "Enter a full URL, for example https://hooks.example.com/taskflow")]
    [StringLength(500)]
    public string TargetUrl { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public List<string> Events { get; set; } = new();
}
