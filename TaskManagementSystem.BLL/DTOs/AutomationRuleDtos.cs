namespace TaskManagementSystem.BLL.DTOs;

public class AutomationRuleDto
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TriggerType { get; set; } = string.Empty;
    public string ActionType { get; set; } = string.Empty;
    public int? DueDateLeadMinutes { get; set; }
    public bool IsEnabled { get; set; }
    public DateTime CreatedAt { get; set; }

    public int? WebhookId { get; set; }
    public string? WebhookName { get; set; }
    public string? AutoAssignUserId { get; set; }

    // Rule only applies to tasks with these labels / in these columns (empty = no restriction)
    public List<int> LabelIds { get; set; } = new();
    public List<int> ColumnIds { get; set; } = new();
}

public class AutomationRuleFormDto
{
    public int ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TriggerType { get; set; } = AutomationTriggers.TaskStatusChanged;
    public string ActionType { get; set; } = AutomationActions.SendNotification;
    public int? DueDateLeadMinutes { get; set; }
    public bool IsEnabled { get; set; } = true;
    public int? WebhookId { get; set; }
    public string? AutoAssignUserId { get; set; }
    public List<int> LabelIds { get; set; } = new();
    public List<int> ColumnIds { get; set; } = new();
}
