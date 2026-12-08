namespace TaskManagementSystem.BLL.Common;

// The events a webhook can subscribe to
public static class WebhookEventNames
{
    public const string TaskCreated = "task.created";
    public const string TaskUpdated = "task.updated";
    public const string TaskMoved = "task.moved";
    public const string TaskCompleted = "task.completed";

    public static readonly string[] All =
    {
        TaskCreated,
        TaskUpdated,
        TaskMoved,
        TaskCompleted,
    };

    public static string LabelFor(string? value) => value switch
    {
        TaskCreated => "Task created",
        TaskUpdated => "Task updated",
        TaskMoved => "Task moved between columns",
        TaskCompleted => "Task completed",
        _ => value ?? "Unknown event",
    };
}
