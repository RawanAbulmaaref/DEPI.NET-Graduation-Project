namespace TaskManagementSystem.BLL.DTOs;

// Allowed values for the string columns of the automation / webhook / filter / dashboard entities.
// The UI dropdowns and the services use the same lists.
public static class AutomationTriggers
{
    public const string TaskStatusChanged = "TaskStatusChanged";
    public const string TaskOverdue = "TaskOverdue";
    public const string TaskDueSoon = "TaskDueSoon";      // uses DueDateLeadMinutes
    public const string PriorityChanged = "PriorityChanged";
    public const string SprintEnded = "SprintEnded";
    public const string CommentAdded = "CommentAdded";

    public static readonly IReadOnlyList<string> All = new[]
    {
        TaskStatusChanged, TaskOverdue, TaskDueSoon, PriorityChanged, SprintEnded, CommentAdded
    };
}

public static class AutomationActions
{
    public const string AssignUser = "AssignUser";              // uses AutoAssignUserId
    public const string SendNotification = "SendNotification";
    public const string SetPriorityHigh = "SetPriorityHigh";
    public const string MoveToNextColumn = "MoveToNextColumn";
    public const string EmailTeam = "EmailTeam";
    public const string CallWebhook = "CallWebhook";            // uses WebhookId

    public static readonly IReadOnlyList<string> All = new[]
    {
        AssignUser, SendNotification, SetPriorityHigh, MoveToNextColumn, EmailTeam, CallWebhook
    };
}

public static class WebhookEventNames
{
    public const string TaskCreated = "task.created";
    public const string TaskUpdated = "task.updated";
    public const string TaskMoved = "task.moved";
    public const string TaskCompleted = "task.completed";
    public const string TaskDeleted = "task.deleted";
    public const string CommentAdded = "comment.added";
    public const string SprintStarted = "sprint.started";
    public const string SprintEnded = "sprint.ended";

    public static readonly IReadOnlyList<string> All = new[]
    {
        TaskCreated, TaskUpdated, TaskMoved, TaskCompleted, TaskDeleted,
        CommentAdded, SprintStarted, SprintEnded
    };
}

public static class FilterSharingScopes
{
    public const string Private = "Private";   // only the owner
    public const string Project = "Project";   // everyone who can view the project

    public static readonly IReadOnlyList<string> All = new[] { Private, Project };
}

public static class DashboardWidgetTypes
{
    public const string TasksByStatus = "TasksByStatus";
    public const string TasksByPriority = "TasksByPriority";
    public const string MyTasks = "MyTasks";
    public const string OverdueTasks = "OverdueTasks";
    public const string UpcomingMilestones = "UpcomingMilestones";
    public const string RecentActivity = "RecentActivity";
    public const string TimeLogged = "TimeLogged";
    public const string SprintProgress = "SprintProgress";

    // Also the default order shown to a new user
    public static readonly IReadOnlyList<string> All = new[]
    {
        TasksByStatus, TasksByPriority, MyTasks, OverdueTasks,
        UpcomingMilestones, RecentActivity, TimeLogged, SprintProgress
    };
}
