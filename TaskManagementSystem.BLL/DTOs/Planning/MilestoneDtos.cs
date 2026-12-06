using System.Globalization;
using TaskManagementSystem.BLL.Common;

namespace TaskManagementSystem.BLL.DTOs.Planning;

public record MilestoneDto(
    int Id,
    int ProjectId,
    string ProjectName,
    string Name,
    DateOnly MilestoneDate,
    string? Description,
    string Status,
    int TaskCount,
    int CompletedTaskCount)
{
    public bool IsCompleted => Status == PlanningStatuses.Completed;

    public bool IsOverdue => !IsCompleted && Status != PlanningStatuses.Cancelled
                             && MilestoneDate < DateOnly.FromDateTime(DateTime.UtcNow);

    public int DaysRemaining => MilestoneDate.DayNumber - DateOnly.FromDateTime(DateTime.UtcNow).DayNumber;

    public int ProgressPercent => TaskCount == 0
        ? (IsCompleted ? 100 : 0)
        : (int)Math.Round(CompletedTaskCount * 100d / TaskCount);

    public string MonthLabel => MilestoneDate.ToString("MMM", CultureInfo.InvariantCulture).ToUpperInvariant();

    public int DayNumber => MilestoneDate.Day;

    public string DateText => MilestoneDate.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);

    public string TimingText
    {
        get
        {
            if (Status == PlanningStatuses.Cancelled)
                return "Cancelled";

            if (IsCompleted)
                return "Completed on schedule";

            if (IsOverdue)
                return $"Overdue by {Math.Abs(DaysRemaining)} days";

            return DaysRemaining == 0
                ? "Due today"
                : $"{DaysRemaining} days left";
        }
    }

    public string StatusPillClass => Status switch
    {
        PlanningStatuses.Completed => "pill-green",
        PlanningStatuses.Cancelled => "pill-coral",
        PlanningStatuses.InProgress => "pill-brand",
        _ => IsOverdue ? "pill-coral" : "pill-amber",
    };

    public string StatusLabel => Status switch
    {
        PlanningStatuses.Completed => "Done",
        PlanningStatuses.InProgress => "In progress",
        PlanningStatuses.Cancelled => "Cancelled",
        _ => IsOverdue ? "Overdue" : "Upcoming",
    };

    public string TimelineIcon => Status switch
    {
        PlanningStatuses.Completed => "check-lg",
        PlanningStatuses.InProgress => "rocket-takeoff",
        PlanningStatuses.Cancelled => "x-lg",
        _ => "flag",
    };
}

public record MilestoneInputDto(
    int ProjectId,
    string Name,
    DateOnly MilestoneDate,
    string? Description,
    string Status);
