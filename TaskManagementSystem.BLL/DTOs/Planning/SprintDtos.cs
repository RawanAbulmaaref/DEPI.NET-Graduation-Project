using System.Globalization;

namespace TaskManagementSystem.BLL.DTOs.Planning;

public record SprintDto(
    int Id,
    int ProjectId,
    string ProjectName,
    string Name,
    DateOnly StartDate,
    DateOnly EndDate,
    string? Goal,
    int TaskCount,
    int CompletedTaskCount,
    double EstimatedHours)
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    public string State
    {
        get
        {
            if (EndDate < Today) return "Completed";
            if (StartDate > Today) return "Planned";
            return "Active";
        }
    }

    public bool IsActive => State == "Active";

    public int TotalDays => Math.Max(1, EndDate.DayNumber - StartDate.DayNumber + 1);

    public int DaysRemaining => Math.Max(0, EndDate.DayNumber - Today.DayNumber);

    public int ProgressPercent => TaskCount == 0
        ? 0
        : (int)Math.Round(CompletedTaskCount * 100d / TaskCount);

    public string DateRangeText => $"{StartDate.ToString("dd MMM", CultureInfo.InvariantCulture)} - {EndDate.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)}";

    public string StatePillClass => State switch
    {
        "Active" => "pill-green",
        "Completed" => "pill-brand",
        _ => "pill-amber",
    };

    public string SummaryText => $"{Name} · {State} · {ProgressPercent}%";
}

public record SprintInputDto(
    int ProjectId,
    string Name,
    DateOnly StartDate,
    DateOnly EndDate,
    string? Goal);
