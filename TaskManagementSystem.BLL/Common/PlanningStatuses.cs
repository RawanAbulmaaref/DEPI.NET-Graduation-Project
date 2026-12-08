namespace TaskManagementSystem.BLL.Common;

// The status values a milestone or sprint can carry. Stored as text, compared everywhere.
public static class PlanningStatuses
{
    public const string Pending = "Pending";
    public const string InProgress = "InProgress";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";

    public static readonly string[] All = { Pending, InProgress, Completed, Cancelled };

    // The values the milestone status dropdown offers
    public static readonly string[] MilestoneStatuses = { Pending, InProgress, Completed, Cancelled };

    public static bool IsValidMilestoneStatus(string? status)
        => !string.IsNullOrWhiteSpace(status)
           && All.Contains(status, StringComparer.OrdinalIgnoreCase);

    public static string Normalize(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
            return Pending;

        var match = All.FirstOrDefault(s => string.Equals(s, status, StringComparison.OrdinalIgnoreCase));
        return match ?? Pending;
    }

    public static string LabelFor(string? status) => status switch
    {
        Completed => "Completed",
        InProgress => "In progress",
        Cancelled => "Cancelled",
        _ => "Pending",
    };
}
