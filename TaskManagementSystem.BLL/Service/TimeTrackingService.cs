using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.BLL.Common;
using TaskManagementSystem.BLL.DTOs.TimeTracking;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;
using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Service;

public class TimeTrackingService : ITimeTrackingService
{
    private const string TimerMethod = "Timer";
    private const string ManualMethod = "Manual";
    private const int MaxWorkNoteLength = 500;

    private readonly IUnitOfWork _unitOfWork;
    private readonly ITimeEntryRepository _timeEntryRepository;
    private readonly ITaskItemRepository _taskRepository;
    private readonly IApplicationUserRepository _userRepository;

    public TimeTrackingService(
        IUnitOfWork unitOfWork,
        ITimeEntryRepository timeEntryRepository,
        ITaskItemRepository taskRepository,
        IApplicationUserRepository userRepository)
    {
        _unitOfWork = unitOfWork;
        _timeEntryRepository = timeEntryRepository;
        _taskRepository = taskRepository;
        _userRepository = userRepository;
    }

    public async Task<TimeTrackingSummaryDto> GetSummaryAsync(string userId, DateOnly weekStart, CancellationToken cancellationToken = default)
    {
        var weekStartUtc = StartOfDayUtc(weekStart);
        var weekEndUtc = weekStartUtc.AddDays(7);

        var entries = await _timeEntryRepository.GetByUserAsync(userId, weekStartUtc, weekEndUtc);
        var running = await GetRunningTimerAsync(userId, cancellationToken);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var days = new List<DailyHoursDto>();
        for (var offset = 0; offset < 7; offset++)
        {
            var date = weekStart.AddDays(offset);
            var minutes = entries.Where(e => DateOnly.FromDateTime(e.StartedAt) == date).Sum(e => e.DurationMinutes);
            days.Add(new DailyHoursDto(date, date.ToString("ddd", CultureInfo.InvariantCulture), minutes, date == today));
        }

        var taskIds = entries.Select(e => e.TaskId).Distinct().ToList();
        var tasks = taskIds.Count == 0
            ? new List<TaskItem>()
            : (await _taskRepository.FindAsync(t => taskIds.Contains(t.Id)));

        var estimatedMinutes = (int)Math.Round(tasks.Sum(t => t.EstimatedHours ?? 0) * 60);
        var actualMinutes = entries.Sum(e => e.DurationMinutes);

        return new TimeTrackingSummaryDto(
            weekStart,
            WeekMinutes: actualMinutes,
            TodayMinutes: days.First(d => d.IsToday).Minutes,
            EntryCount: entries.Count,
            TrackedTaskCount: taskIds.Count,
            EstimatedMinutes: estimatedMinutes,
            ActualMinutes: actualMinutes,
            Days: days,
            RecentEntries: entries.Take(8).Select(MapEntry).ToList(),
            RunningTimer: running);
    }

    public async Task<RunningTimerDto?> GetRunningTimerAsync(string userId, CancellationToken cancellationToken = default)
    {
        var running = await _timeEntryRepository.GetRunningAsync(userId);
        if (running == null)
            return null;

        var elapsed = (int)Math.Max(0, (DateTime.UtcNow - running.StartedAt).TotalMinutes);
        return new RunningTimerDto(running.Id, running.TaskId, running.Task?.Title ?? string.Empty, running.StartedAt, elapsed);
    }

    public async Task<IReadOnlyList<TimeEntryDto>> GetTaskEntriesAsync(int taskId, CancellationToken cancellationToken = default)
    {
        var entries = await _timeEntryRepository.GetByTaskAsync(taskId);
        return entries.Select(MapEntry).ToList();
    }

    public async Task<ServiceResult<TimeEntryDto>> StartTimerAsync(string userId, int taskId, CancellationToken cancellationToken = default)
    {
        var task = await _taskRepository.GetByIdAsync(taskId);
        if (task == null)
            return ServiceResult<TimeEntryDto>.Failure("The task you tried to track was not found.");

        if (task.IsArchived)
            return ServiceResult<TimeEntryDto>.Failure("You cannot track time on an archived task.");

        var running = await _timeEntryRepository.GetRunningAsync(userId);
        if (running != null)
            return ServiceResult<TimeEntryDto>.Failure("A timer is already running. Stop it before you start a new one.");

        var entry = new TimeEntry
        {
            TaskId = taskId,
            UserId = userId,
            StartedAt = DateTime.UtcNow,
            EndedAt = null,
            DurationMinutes = 0,
            EntryMethod = TimerMethod,
        };

        await _timeEntryRepository.AddAsync(entry);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        entry.Task = task;
        entry.User = await _userRepository.GetByIdAsync(userId) ?? entry.User;
        return ServiceResult<TimeEntryDto>.Success(MapEntry(entry));
    }

    public async Task<ServiceResult<TimeEntryDto>> StopTimerAsync(string userId, CancellationToken cancellationToken = default)
    {
        var running = await _timeEntryRepository.GetRunningAsync(userId);
        if (running == null)
            return ServiceResult<TimeEntryDto>.Failure("There is no running timer to stop.");

        var endedAt = DateTime.UtcNow;
        running.EndedAt = endedAt;
        running.DurationMinutes = (int)Math.Round((endedAt - running.StartedAt).TotalMinutes);

        _timeEntryRepository.Update(running);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        running.User = await _userRepository.GetByIdAsync(userId) ?? running.User;
        return ServiceResult<TimeEntryDto>.Success(MapEntry(running));
    }

    public async Task<ServiceResult<TimeEntryDto>> AddManualEntryAsync(string userId, TimeEntryInputDto input, CancellationToken cancellationToken = default)
    {
        var task = await _taskRepository.GetByIdAsync(input.TaskId);
        if (task == null)
            return ServiceResult<TimeEntryDto>.Failure("Choose a task for the time entry.");

        if (task.IsArchived)
            return ServiceResult<TimeEntryDto>.Failure("You cannot log time on an archived task.");

        if (input.StartedAt == default)
            return ServiceResult<TimeEntryDto>.Failure("Enter the start time of the work.");

        if (input.EndedAt == default)
            return ServiceResult<TimeEntryDto>.Failure("Enter the end time of the work.");

        if (input.EndedAt <= input.StartedAt)
            return ServiceResult<TimeEntryDto>.Failure("The end time must be after the start time.");

        if (!string.IsNullOrWhiteSpace(input.WorkNote) && input.WorkNote.Length > MaxWorkNoteLength)
            return ServiceResult<TimeEntryDto>.Failure($"The note cannot be longer than {MaxWorkNoteLength} characters.");

        var minutes = (int)Math.Round((input.EndedAt - input.StartedAt).TotalMinutes);
        if (minutes <= 0)
            return ServiceResult<TimeEntryDto>.Failure("The entry has to be at least one minute long.");

        var entry = new TimeEntry
        {
            TaskId = input.TaskId,
            UserId = userId,
            StartedAt = input.StartedAt,
            EndedAt = input.EndedAt,
            DurationMinutes = minutes,
            EntryMethod = ManualMethod,
            WorkNote = string.IsNullOrWhiteSpace(input.WorkNote) ? null : input.WorkNote.Trim(),
        };

        await _timeEntryRepository.AddAsync(entry);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        entry.Task = task;
        entry.User = await _userRepository.GetByIdAsync(userId) ?? entry.User;
        return ServiceResult<TimeEntryDto>.Success(MapEntry(entry));
    }

    public async Task<ServiceResult> DeleteEntryAsync(string userId, int timeEntryId, CancellationToken cancellationToken = default)
    {
        var entry = await _timeEntryRepository.GetByIdAsync(timeEntryId);
        if (entry == null)
            return ServiceResult.Failure("That time entry no longer exists.");

        if (!string.Equals(entry.UserId, userId, StringComparison.Ordinal))
            return ServiceResult.Failure("You can only delete your own time entries.");

        _timeEntryRepository.Remove(entry);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    public async Task<IReadOnlyList<EstimateVsActualDto>> GetEstimateVsActualAsync(int projectId, CancellationToken cancellationToken = default)
    {
        var tasks = await _taskRepository.Query(true)
            .Where(t => t.Column.Board.ProjectId == projectId && !t.IsArchived)
            .Select(t => new { t.Id, t.Title, ColumnName = t.Column.Name, t.EstimatedHours, t.CompletedAt })
            .ToListAsync(cancellationToken);

        if (tasks.Count == 0)
            return Array.Empty<EstimateVsActualDto>();

        var taskIds = tasks.Select(t => t.Id).ToList();
        var entries = await _timeEntryRepository.GetByTasksAsync(taskIds);

        return tasks
            .Select(t => new EstimateVsActualDto(
                t.Id,
                t.Title,
                t.ColumnName,
                t.EstimatedHours ?? 0,
                entries.Where(e => e.TaskId == t.Id).Sum(e => e.DurationMinutes),
                t.CompletedAt != null))
            .Where(dto => dto.EstimatedHours > 0 || dto.ActualMinutes > 0)
            .OrderByDescending(dto => dto.IsOverEstimate)
            .ThenBy(dto => dto.TaskTitle)
            .ToList();
    }

    public async Task<IReadOnlyList<TimesheetRowDto>> GetTimesheetAsync(string userId, DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken = default)
    {
        var entries = await _timeEntryRepository.GetByUserAsync(userId, StartOfDayUtc(fromDate), StartOfDayUtc(toDate.AddDays(1)));

        return entries
            .OrderBy(e => e.StartedAt)
            .Select(e => new TimesheetRowDto(
                DateOnly.FromDateTime(e.StartedAt),
                e.Task?.Title ?? string.Empty,
                e.Task?.Column?.Board?.Project?.Name ?? string.Empty,
                e.DurationMinutes,
                e.EntryMethod,
                e.WorkNote))
            .ToList();
    }

    public async Task<TimesheetExportDto> ExportTimesheetCsvAsync(string userId, DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken = default)
    {
        var rows = await GetTimesheetAsync(userId, fromDate, toDate, cancellationToken);

        var builder = new StringBuilder();
        builder.AppendLine("Date,Task,Project,Entry method,Minutes,Hours,Note");

        foreach (var row in rows)
        {
            builder.Append(row.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append(',')
                   .Append(Escape(row.TaskTitle)).Append(',')
                   .Append(Escape(row.ProjectName)).Append(',')
                   .Append(Escape(row.EntryMethod)).Append(',')
                   .Append(row.Minutes.ToString(CultureInfo.InvariantCulture)).Append(',')
                   .Append(DurationFormat.ToHours(row.Minutes).ToString("0.00", CultureInfo.InvariantCulture)).Append(',')
                   .Append(Escape(row.WorkNote ?? string.Empty))
                   .AppendLine();
        }

        builder.Append("Total,,,,")
               .Append(rows.Sum(r => r.Minutes).ToString(CultureInfo.InvariantCulture)).Append(',')
               .Append(DurationFormat.ToHours(rows.Sum(r => r.Minutes)).ToString("0.00", CultureInfo.InvariantCulture))
               .AppendLine();

        var bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetBytes(builder.ToString());
        var fileName = $"timesheet-{fromDate:yyyyMMdd}-{toDate:yyyyMMdd}.csv";

        return new TimesheetExportDto(fileName, "text/csv", bytes);
    }

    private static string Escape(string value)
    {
        if (value.Contains('"') || value.Contains(',') || value.Contains('\n') || value.Contains('\r'))
            return "\"" + value.Replace("\"", "\"\"") + "\"";

        return value;
    }

    private static DateTime StartOfDayUtc(DateOnly date)
        => DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);

    private static TimeEntryDto MapEntry(TimeEntry entry)
        => new(
            entry.Id,
            entry.TaskId,
            entry.Task?.Title ?? string.Empty,
            entry.Task?.Column?.Board?.Project?.Name ?? string.Empty,
            entry.UserId,
            entry.User == null ? string.Empty : $"{entry.User.FirstName} {entry.User.LastName}".Trim(),
            entry.StartedAt,
            entry.EndedAt,
            entry.DurationMinutes,
            entry.EntryMethod,
            entry.WorkNote);
}
