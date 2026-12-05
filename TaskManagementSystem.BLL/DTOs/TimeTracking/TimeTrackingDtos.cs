using TaskManagementSystem.BLL.Common;

namespace TaskManagementSystem.BLL.DTOs.TimeTracking;

public record TimeEntryDto(
    int Id,
    int TaskId,
    string TaskTitle,
    string ProjectName,
    string UserId,
    string UserName,
    DateTime StartedAt,
    DateTime? EndedAt,
    int DurationMinutes,
    string EntryMethod,
    string? WorkNote)
{
    public string DurationText => DurationFormat.FromMinutes(DurationMinutes);
    public bool IsRunning => EndedAt == null;
}

public record RunningTimerDto(
    int TimeEntryId,
    int TaskId,
    string TaskTitle,
    DateTime StartedAt,
    int ElapsedMinutes)
{
    public string ElapsedText
    {
        get
        {
            var seconds = Math.Max(0, (int)(DateTime.UtcNow - StartedAt).TotalSeconds);
            return $"{seconds / 3600:00}:{seconds % 3600 / 60:00}:{seconds % 60:00}";
        }
    }
}

public record DailyHoursDto(DateOnly Date, string DayLabel, int Minutes, bool IsToday)
{
    public string MinutesText => DurationFormat.FromMinutes(Minutes);
    public double Hours => Math.Round(Minutes / 60d, 2);
}

// One screen's worth of time tracking data: the week bars, the recent entries and the timer
public record TimeTrackingSummaryDto(
    DateOnly WeekStart,
    int WeekMinutes,
    int TodayMinutes,
    int EntryCount,
    int TrackedTaskCount,
    int EstimatedMinutes,
    int ActualMinutes,
    IReadOnlyList<DailyHoursDto> Days,
    IReadOnlyList<TimeEntryDto> RecentEntries,
    RunningTimerDto? RunningTimer)
{
    public string WeekMinutesText => DurationFormat.FromMinutes(WeekMinutes);
    public string TodayMinutesText => DurationFormat.FromMinutes(TodayMinutes);
    public string EstimatedText => DurationFormat.FromMinutes(EstimatedMinutes);
    public string ActualText => DurationFormat.FromMinutes(ActualMinutes);

    // Positive means the tracked work came in under the estimate
    public int VarianceMinutes => EstimatedMinutes - ActualMinutes;
    public string VarianceText => DurationFormat.SignedFromMinutes(VarianceMinutes);
    public bool IsUnderEstimate => VarianceMinutes >= 0;

    // The tallest day fills the week chart
    public int PeakDayMinutes => Days.Count == 0 ? 0 : Days.Max(d => d.Minutes);

    public int PercentOfPeak(DailyHoursDto day)
        => PeakDayMinutes <= 0 ? 0 : (int)Math.Round(day.Minutes * 100d / PeakDayMinutes);
}

public record EstimateVsActualDto(
    int TaskId,
    string TaskTitle,
    string ColumnName,
    double EstimatedHours,
    int ActualMinutes,
    bool IsCompleted)
{
    public int EstimatedMinutes => (int)Math.Round(EstimatedHours * 60);
    public int VarianceMinutes => EstimatedMinutes - ActualMinutes;
    public string VarianceText => DurationFormat.SignedFromMinutes(VarianceMinutes);
    public bool IsOverEstimate => VarianceMinutes < 0;
    public string EstimatedText => DurationFormat.FromMinutes(EstimatedMinutes);
    public string ActualText => DurationFormat.FromMinutes(ActualMinutes);

    public int CompletionPercent
    {
        get
        {
            if (EstimatedMinutes <= 0)
                return IsCompleted ? 100 : 0;

            return Math.Min(100, (int)Math.Round(ActualMinutes * 100d / EstimatedMinutes));
        }
    }
}

public record TimesheetRowDto(
    DateOnly Date,
    string TaskTitle,
    string ProjectName,
    int Minutes,
    string EntryMethod,
    string? WorkNote)
{
    public string MinutesText => DurationFormat.FromMinutes(Minutes);
}

public record TimesheetExportDto(string FileName, string ContentType, byte[] Content);

// Posted from the "log time manually" form
public record TimeEntryInputDto(int TaskId, DateTime StartedAt, DateTime EndedAt, string? WorkNote);
