using System.Globalization;

namespace TaskManagementSystem.BLL.DTOs.Dashboard;

// One stat card at the top of the dashboard
public record DashboardStatDto(string Label, string Value, string Meta, string Icon, string Tone);

// One slice of the "tasks by status" pie: the column name and how many tasks sit in it
public record StatusSliceDto(string Status, int Count, string Color);

// One row of the project progress list
public record ProjectProgressDto(
    int ProjectId,
    string Name,
    int TotalTasks,
    int CompletedTasks,
    DateOnly? EarliestDue,
    int OverdueTasks)
{
    public int Percent => TotalTasks == 0 ? 0 : (int)Math.Round(CompletedTasks * 100d / TotalTasks);

    public string Initials
    {
        get
        {
            var words = (Name ?? string.Empty)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Take(2)
                .Select(w => char.ToUpperInvariant(w[0]));

            var text = string.Concat(words);
            return string.IsNullOrEmpty(text) ? "PR" : text;
        }
    }

    public string DueText => EarliestDue.HasValue
        ? EarliestDue.Value.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)
        : "No due date";

    public string StatusPillClass
    {
        get
        {
            if (OverdueTasks > 0) return "pill-coral";
            if (Percent >= 100) return "pill-green";
            return "pill-brand";
        }
    }

    public string StatusLabel
    {
        get
        {
            if (OverdueTasks > 0) return $"{OverdueTasks} overdue";
            if (Percent >= 100) return "Done";
            if (Percent == 0) return "Not started";
            return "On track";
        }
    }
}

// Open tasks per member, used by the workload chart and the report table
public record MemberWorkloadDto(string UserId, string Name, int OpenTasks, int Percent)
{
    public string Initials
    {
        get
        {
            var words = (Name ?? string.Empty)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Take(2)
                .Select(w => char.ToUpperInvariant(w[0]));

            var text = string.Concat(words);
            return string.IsNullOrEmpty(text) ? "?" : text;
        }
    }

    public string LoadText => OpenTasks == 1 ? "1 open task" : $"{OpenTasks} open tasks";
}

// One row of the overdue task list
public record OverdueTaskDto(
    int Id,
    string Title,
    string ProjectName,
    DateOnly DueDate,
    int DaysOverdue,
    string Priority)
{
    public string DueText => DueDate.ToString("dd MMM", CultureInfo.InvariantCulture);

    public string PriorityPillClass => Priority switch
    {
        "Critical" => "pill-coral",
        "High" => "pill-coral",
        "Low" => "pill-slate",
        _ => "pill-amber",
    };
}

// One dashboard widget: which one, where it sits and whether it is shown
public record DashboardWidgetDto(
    int Id,
    string WidgetType,
    string Title,
    string Description,
    int DisplayPosition,
    bool IsVisible);

// Posted back from the customize screen
public record DashboardWidgetInputDto(int Id, int DisplayPosition, bool IsVisible);

// Created vs completed tasks per day, for the trend chart
public record DashboardTrendDto(
    IReadOnlyList<string> Labels,
    IReadOnlyList<int> Created,
    IReadOnlyList<int> Completed);

// Everything the dashboard and the reports screen render in one pass
public class DashboardSummaryDto
{
    public DashboardSummaryDto(
        int? projectId,
        string scopeName,
        int totalTasks,
        int completedTasks,
        int overdueTaskCount,
        int activeProjects,
        int activeSprints,
        int upcomingMilestones,
        double estimatedHours,
        double actualHours,
        IReadOnlyList<DashboardStatDto> stats,
        IReadOnlyList<StatusSliceDto> tasksByStatus,
        IReadOnlyList<ProjectProgressDto> projectProgress,
        IReadOnlyList<MemberWorkloadDto> workload,
        IReadOnlyList<OverdueTaskDto> overdueTasks,
        IReadOnlyList<DashboardWidgetDto> widgets)
    {
        ProjectId = projectId;
        ScopeName = scopeName;
        TotalTasks = totalTasks;
        CompletedTasks = completedTasks;
        OverdueTaskCount = overdueTaskCount;
        ActiveProjects = activeProjects;
        ActiveSprints = activeSprints;
        UpcomingMilestones = upcomingMilestones;
        EstimatedHours = estimatedHours;
        ActualHours = actualHours;
        Stats = stats;
        TasksByStatus = tasksByStatus;
        ProjectProgress = projectProgress;
        Workload = workload;
        OverdueTasks = overdueTasks;
        Widgets = widgets;
    }

    public int? ProjectId { get; }
    public string ScopeName { get; }
    public int TotalTasks { get; }
    public int CompletedTasks { get; }
    public int OverdueTaskCount { get; }
    public int ActiveProjects { get; }
    public int ActiveSprints { get; }
    public int UpcomingMilestones { get; }
    public double EstimatedHours { get; }
    public double ActualHours { get; }
    public IReadOnlyList<DashboardStatDto> Stats { get; }
    public IReadOnlyList<StatusSliceDto> TasksByStatus { get; }
    public IReadOnlyList<ProjectProgressDto> ProjectProgress { get; }
    public IReadOnlyList<MemberWorkloadDto> Workload { get; }
    public IReadOnlyList<OverdueTaskDto> OverdueTasks { get; }
    public IReadOnlyList<DashboardWidgetDto> Widgets { get; }

    public int CompletionRatePercent => TotalTasks == 0
        ? 0
        : (int)Math.Round(CompletedTasks * 100d / TotalTasks);

    public string EstimatedHoursText => $"{EstimatedHours:0.0}h";
    public string TrackedHoursText => $"{ActualHours:0.0}h";

    public double VarianceHours => Math.Round(ActualHours - EstimatedHours, 2);

    // A widget that has never been saved for this user counts as visible
    public bool IsWidgetVisible(string widgetType)
        => Widgets.FirstOrDefault(w => string.Equals(w.WidgetType, widgetType, StringComparison.OrdinalIgnoreCase))?.IsVisible ?? true;
}
