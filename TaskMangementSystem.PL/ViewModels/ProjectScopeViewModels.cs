using System.Text.Json;
using TaskManagementSystem.BLL.DTOs;

namespace TaskMangementSystem.PL.ViewModels
{
    // Shared by the screens that work on one project of the current workspace
    // (automation rules, webhooks, saved filters)
    public class ProjectScopeViewModel
    {
        public int WorkspaceId { get; set; }
        public string WorkspaceName { get; set; } = string.Empty;

        // false when the user does not have the permission this screen needs
        public bool HasPermission { get; set; }

        public IReadOnlyList<ProjectOptionDto> Projects { get; set; } = new List<ProjectOptionDto>();
        public int? ProjectId { get; set; }
        public string? ProjectName => Projects.FirstOrDefault(p => p.Id == ProjectId)?.Name;
    }

    // ------------------------------------------------------------------ automation

    public class AutomationIndexViewModel : ProjectScopeViewModel
    {
        public IReadOnlyList<AutomationRuleDto> Rules { get; set; } = new List<AutomationRuleDto>();
    }

    public class AutomationFormViewModel
    {
        public int? RuleId { get; set; }
        public string WorkspaceName { get; set; } = string.Empty;
        public string ProjectName { get; set; } = string.Empty;
        public AutomationRuleFormDto Form { get; set; } = new();
        public AutomationRuleOptionsDto Options { get; set; } = new();
        public bool IsEdit => RuleId.HasValue;
    }

    // ------------------------------------------------------------------ webhooks

    public class WebhookIndexViewModel : ProjectScopeViewModel
    {
        public IReadOnlyList<WebhookDto> Webhooks { get; set; } = new List<WebhookDto>();
    }

    public class WebhookFormViewModel
    {
        public int? WebhookId { get; set; }
        public string WorkspaceName { get; set; } = string.Empty;
        public string ProjectName { get; set; } = string.Empty;
        public WebhookFormDto Form { get; set; } = new();
        public bool IsEdit => WebhookId.HasValue;
    }

    // ------------------------------------------------------------------ saved filters

    public class SavedFilterIndexViewModel : ProjectScopeViewModel
    {
        public IReadOnlyList<SavedFilterDto> Filters { get; set; } = new List<SavedFilterDto>();
    }

    // The form edits the filter as simple fields; they are stored in SavedFilter.CriteriaJson
    public class SavedFilterFormViewModel
    {
        public int? FilterId { get; set; }
        public string WorkspaceName { get; set; } = string.Empty;
        public IReadOnlyList<ProjectOptionDto> Projects { get; set; } = new List<ProjectOptionDto>();
        public SavedFilterInput Input { get; set; } = new();
        public bool IsEdit => FilterId.HasValue;
    }

    public class SavedFilterInput
    {
        public int? ProjectId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string SharingScope { get; set; } = FilterSharingScopes.Private;

        public string? Keyword { get; set; }
        public string? Priority { get; set; }
        public string? Status { get; set; }
        public bool AssignedToMe { get; set; }
        public bool OverdueOnly { get; set; }

        public SavedFilterFormDto ToDto() => new()
        {
            ProjectId = ProjectId,
            Name = Name ?? string.Empty,
            SharingScope = SharingScope,
            CriteriaJson = JsonSerializer.Serialize(new FilterCriteria
            {
                Keyword = Clean(Keyword),
                Priority = Clean(Priority),
                Status = Clean(Status),
                AssignedToMe = AssignedToMe,
                OverdueOnly = OverdueOnly
            }, FilterCriteria.JsonOptions)
        };

        public static SavedFilterInput FromDto(SavedFilterDto dto)
        {
            var c = FilterCriteria.Parse(dto.CriteriaJson);
            return new SavedFilterInput
            {
                ProjectId = dto.ProjectId,
                Name = dto.Name,
                SharingScope = dto.SharingScope,
                Keyword = c.Keyword,
                Priority = c.Priority,
                Status = c.Status,
                AssignedToMe = c.AssignedToMe,
                OverdueOnly = c.OverdueOnly
            };
        }

        private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
    }

    public class FilterCriteria
    {
        public static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        public static readonly string[] Priorities = { "Low", "Medium", "High", "Critical" };

        public string? Keyword { get; set; }
        public string? Priority { get; set; }
        public string? Status { get; set; }
        public bool AssignedToMe { get; set; }
        public bool OverdueOnly { get; set; }

        public static FilterCriteria Parse(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new FilterCriteria();
            try { return JsonSerializer.Deserialize<FilterCriteria>(json, JsonOptions) ?? new FilterCriteria(); }
            catch (JsonException) { return new FilterCriteria(); }
        }

        // "Priority is High · Overdue only" - shown in the list
        public static string Describe(string? json)
        {
            var c = Parse(json);
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(c.Keyword)) parts.Add($"Contains \"{c.Keyword}\"");
            if (!string.IsNullOrWhiteSpace(c.Priority)) parts.Add($"Priority is {c.Priority}");
            if (!string.IsNullOrWhiteSpace(c.Status)) parts.Add($"Status is {c.Status}");
            if (c.AssignedToMe) parts.Add("Assigned to me");
            if (c.OverdueOnly) parts.Add("Overdue only");
            return parts.Count == 0 ? "No conditions (all tasks)" : string.Join(" · ", parts);
        }
    }

    // ------------------------------------------------------------------ dashboard

    public class DashboardCustomizeViewModel
    {
        public IReadOnlyList<DashboardWidgetDto> Widgets { get; set; } = new List<DashboardWidgetDto>();
    }

    // Names shown for the string values stored in the database
    public static class DisplayNames
    {
        public static string Trigger(string v) => v switch
        {
            AutomationTriggers.TaskStatusChanged => "Task status changes",
            AutomationTriggers.TaskOverdue => "Task becomes overdue",
            AutomationTriggers.TaskDueSoon => "Task is due soon",
            AutomationTriggers.PriorityChanged => "Priority changes",
            AutomationTriggers.SprintEnded => "Sprint end date is reached",
            AutomationTriggers.CommentAdded => "Comment is added",
            _ => v
        };

        public static string Action(string v) => v switch
        {
            AutomationActions.AssignUser => "Assign to a person",
            AutomationActions.SendNotification => "Send notification",
            AutomationActions.SetPriorityHigh => "Set priority to High",
            AutomationActions.MoveToNextColumn => "Move to next column",
            AutomationActions.EmailTeam => "Email the team",
            AutomationActions.CallWebhook => "Call a webhook",
            _ => v
        };

        public static string Widget(string v) => v switch
        {
            DashboardWidgetTypes.TasksByStatus => "Tasks by status",
            DashboardWidgetTypes.TasksByPriority => "Tasks by priority",
            DashboardWidgetTypes.MyTasks => "My tasks",
            DashboardWidgetTypes.OverdueTasks => "Overdue tasks",
            DashboardWidgetTypes.UpcomingMilestones => "Upcoming milestones",
            DashboardWidgetTypes.RecentActivity => "Recent activity",
            DashboardWidgetTypes.TimeLogged => "Time logged",
            DashboardWidgetTypes.SprintProgress => "Sprint progress",
            _ => v
        };

        public static string WidgetIcon(string v) => v switch
        {
            DashboardWidgetTypes.TasksByStatus => "bi-kanban",
            DashboardWidgetTypes.TasksByPriority => "bi-flag",
            DashboardWidgetTypes.MyTasks => "bi-check2-square",
            DashboardWidgetTypes.OverdueTasks => "bi-exclamation-circle",
            DashboardWidgetTypes.UpcomingMilestones => "bi-signpost-split",
            DashboardWidgetTypes.RecentActivity => "bi-activity",
            DashboardWidgetTypes.TimeLogged => "bi-clock",
            DashboardWidgetTypes.SprintProgress => "bi-speedometer2",
            _ => "bi-grid"
        };
    }
}
