namespace TaskManagementSystem.BLL.Common;

// One entry of the action dropdown
public record AutomationActionOption(string Value, string Label, string Description);

// What an automation rule does when it fires
public static class AutomationActionTypes
{
    public const string Notify = "Notify";
    public const string AutoAssign = "AutoAssign";
    public const string MoveToColumn = "MoveToColumn";
    public const string AddLabels = "AddLabels";
    public const string CallWebhook = "CallWebhook";

    public static readonly AutomationActionOption[] All =
    {
        new(Notify, "Send an in-app notification", "The people on the task get a notification in the bell menu."),
        new(AutoAssign, "Assign the task to a member", "Sets the assignee of the task to the member you pick."),
        new(MoveToColumn, "Move the task to a column", "Moves the task into the column you pick."),
        new(AddLabels, "Add labels to the task", "Attaches the labels you pick to the task."),
        new(CallWebhook, "Call a webhook", "Sends the event to the webhook you pick."),
    };

    public static bool IsValid(string? value)
        => !string.IsNullOrWhiteSpace(value)
           && All.Any(o => string.Equals(o.Value, value, StringComparison.OrdinalIgnoreCase));

    public static string LabelFor(string? value)
        => All.FirstOrDefault(o => string.Equals(o.Value, value, StringComparison.OrdinalIgnoreCase))?.Label ?? "Unknown action";
}
