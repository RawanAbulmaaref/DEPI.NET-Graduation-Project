namespace TaskManagementSystem.BLL.DTOs.Planning;

// One point per day of the sprint. ActualHours is null for days that have not happened yet.
public record BurndownPointDto(DateOnly Date, double IdealHours, double? ActualHours)
{
    public string Label => Date.ToString("dd MMM");
}

public record BurndownDto(
    int SprintId,
    string SprintName,
    DateOnly StartDate,
    DateOnly EndDate,
    double TotalHours,
    double CompletedHours,
    string State,
    IReadOnlyList<BurndownPointDto> Points)
{
    public double RemainingHours => Math.Round(Math.Max(0, TotalHours - CompletedHours), 2);

    public bool HasData => Points.Count > 0 && TotalHours > 0;
}

public record VelocityPointDto(
    int SprintId,
    string SprintName,
    DateOnly EndDate,
    int CompletedTasks,
    double CompletedHours,
    double PlannedHours)
{
    public string Label => SprintName;
}

public record VelocityDto(
    int ProjectId,
    IReadOnlyList<VelocityPointDto> Sprints,
    double AverageCompletedHours,
    double AverageCompletedTasks)
{
    public bool HasData => Sprints.Count > 0;
}
