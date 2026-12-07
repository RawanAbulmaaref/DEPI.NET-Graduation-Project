namespace TaskManagementSystem.BLL.Common;

// One entry of the trigger dropdown: the stored value, the short label and the hint under it
public record AutomationTriggerOption(string Value, string Label, string Description);

// What starts an automation rule
public static class AutomationTriggerTypes
{
    public const string TaskCreated = "TaskCreated";
    public const string TaskStatusChanged = "TaskStatusChanged";
    public const string TaskDueDateApproaching = "TaskDueDateApproaching";
    public const string AllSubtasksCompleted = "AllSubtasksCompleted";
    public const string PriorityChanged = "PriorityChanged";

    public static readonly AutomationTriggerOption[] All =
    {
        new(TaskCreated, "A task is created", "Runs once for every new task on the board."),
        new(TaskStatusChanged, "A task changes column", "Runs when a task is dragged into another column."),
        new(TaskDueDateApproaching, "A due date is approaching", "Runs ahead of the due date by the number of minutes you set."),
        new(AllSubtasksCompleted, "Every subtask is done", "Runs when the last checklist item of a task is ticked."),
        new(PriorityChanged, "The priority changes", "Runs when a task is moved to another priority."),
    };

    public static bool IsValid(string? value)
        => !string.IsNullOrWhiteSpace(value)
           && All.Any(o => string.Equals(o.Value, value, StringComparison.OrdinalIgnoreCase));

    public static string LabelFor(string? value)
        => All.FirstOrDefault(o => string.Equals(o.Value, value, StringComparison.OrdinalIgnoreCase))?.Label ?? "Unknown trigger";
}
