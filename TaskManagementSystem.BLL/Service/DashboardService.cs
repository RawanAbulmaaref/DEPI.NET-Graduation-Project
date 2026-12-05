using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.BLL.DTOs.Dashboard;
using TaskManagementSystem.BLL.Service.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class DashboardService : IDashboardService
{
    private static readonly string[] SliceColors =
    {
        "#5b4bff", "#3b9cff", "#12b886", "#f59f00", "#ff5d6c", "#8b5cf6", "#0ea5e9", "#94a3b8",
    };

    private readonly ITaskItemRepository _taskRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly ISprintRepository _sprintRepository;
    private readonly IMilestoneRepository _milestoneRepository;
    private readonly ITimeEntryRepository _timeEntryRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDashboardWidgetService _widgetService;

    public DashboardService(
        ITaskItemRepository taskRepository,
        IProjectRepository projectRepository,
        ISprintRepository sprintRepository,
        IMilestoneRepository milestoneRepository,
        ITimeEntryRepository timeEntryRepository,
        IUnitOfWork unitOfWork,
        IDashboardWidgetService widgetService)
    {
        _taskRepository = taskRepository;
        _projectRepository = projectRepository;
        _sprintRepository = sprintRepository;
        _milestoneRepository = milestoneRepository;
        _timeEntryRepository = timeEntryRepository;
        _unitOfWork = unitOfWork;
        _widgetService = widgetService;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(int? projectId, string userId, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var tasksQuery = _taskRepository.Query(true).Where(t => !t.IsArchived);
        if (projectId.HasValue)
            tasksQuery = tasksQuery.Where(t => t.Column.Board.ProjectId == projectId.Value);

        var tasks = await tasksQuery
            .Select(t => new
            {
                t.Id,
                t.Title,
                t.Priority,
                t.DueDate,
                t.CompletedAt,
                t.EstimatedHours,
                ColumnName = t.Column.Name,
                ProjectId = t.Column.Board.ProjectId,
                ProjectName = t.Column.Board.Project.Name,
            })
            .ToListAsync(cancellationToken);

        var completedTasks = tasks.Count(t => t.CompletedAt != null);
        var overdue = tasks
            .Where(t => t.CompletedAt == null && t.DueDate != null && DateOnly.FromDateTime(t.DueDate.Value) < today)
            .OrderBy(t => t.DueDate)
            .ToList();

        var statusSlices = tasks
            .GroupBy(t => t.ColumnName)
            .OrderByDescending(g => g.Count())
            .Select((g, index) => new StatusSliceDto(g.Key, g.Count(), SliceColors[index % SliceColors.Length]))
            .ToList();

        var projectProgress = tasks
            .GroupBy(t => new { t.ProjectId, t.ProjectName })
            .Select(g => new ProjectProgressDto(
                g.Key.ProjectId,
                g.Key.ProjectName,
                g.Count(),
                g.Count(t => t.CompletedAt != null),
                g.Where(t => t.DueDate != null).Select(t => (DateOnly?)DateOnly.FromDateTime(t.DueDate!.Value)).Min(),
                g.Count(t => t.CompletedAt == null && t.DueDate != null && DateOnly.FromDateTime(t.DueDate.Value) < today)))
            .OrderByDescending(p => p.TotalTasks)
            .ToList();

        var taskIds = tasks.Select(t => t.Id).ToList();
        var entries = taskIds.Count == 0
            ? new List<TimeEntry>()
            : (await _timeEntryRepository.GetByTasksAsync(taskIds)).ToList();

        var estimatedHours = Math.Round(tasks.Sum(t => t.EstimatedHours ?? 0), 2);
        var actualHours = Math.Round(entries.Sum(e => e.DurationMinutes) / 60d, 2);

        var workload = await GetWorkloadAsync(projectId, cancellationToken);
        var activeProjects = await CountActiveProjectsAsync(projectId, cancellationToken);
        var activeSprints = await CountActiveSprintsAsync(projectId, today, cancellationToken);
        var milestones = await CountUpcomingMilestonesAsync(projectId, today, cancellationToken);
        var widgets = await _widgetService.GetOrCreateForUserAsync(userId, cancellationToken);

        var peakLoad = workload.Count == 0 ? 0 : workload.Max(w => w.Percent);

        var stats = new List<DashboardStatDto>
        {
            new("Tasks completed", completedTasks.ToString(),
                $"{CompletionPercentOf(tasks.Count, completedTasks)}% of {tasks.Count} tasks", "check2-square", "primary"),
            new("Active projects", activeProjects.ToString(),
                $"{overdue.Count} overdue task(s)", "folder", "blue"),
            new("Hours tracked", actualHours.ToString("0.0"),
                $"{estimatedHours:0.0}h estimated", "clock", "amber"),
            new("Team workload", $"{peakLoad}%",
                peakLoad >= 90 ? "Over capacity" : "Healthy capacity", "people", "green"),
        };

        var overdueDtos = overdue
            .Take(8)
            .Select(t => new OverdueTaskDto(
                t.Id,
                t.Title,
                t.ProjectName,
                DateOnly.FromDateTime(t.DueDate!.Value),
                today.DayNumber - DateOnly.FromDateTime(t.DueDate.Value).DayNumber,
                t.Priority))
            .ToList();

        var scopeName = projectId.HasValue
            ? projectProgress.FirstOrDefault()?.Name ?? (await _projectRepository.GetByIdAsync(projectId.Value))?.Name ?? "Project"
            : "All projects";

        return new DashboardSummaryDto(
            projectId,
            scopeName,
            tasks.Count,
            completedTasks,
            overdue.Count,
            activeProjects,
            activeSprints,
            milestones,
            estimatedHours,
            actualHours,
            stats,
            statusSlices,
            projectProgress,
            workload,
            overdueDtos,
            widgets);
    }

    public async Task<DashboardTrendDto> GetTrendAsync(int? projectId, int days = 30, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var from = today.AddDays(-(Math.Max(1, days) - 1));

        var rows = await _taskRepository.Query(true)
            .Where(t => !t.IsArchived && (projectId == null || t.Column.Board.ProjectId == projectId))
            .Select(t => new { t.CreatedAt, t.CompletedAt })
            .ToListAsync(cancellationToken);

        var labels = new List<string>();
        var created = new List<int>();
        var completed = new List<int>();

        for (var day = from; day <= today; day = day.AddDays(1))
        {
            labels.Add(day.ToString("dd MMM"));
            created.Add(rows.Count(t => DateOnly.FromDateTime(t.CreatedAt) == day));
            completed.Add(rows.Count(t => t.CompletedAt != null && DateOnly.FromDateTime(t.CompletedAt.Value) == day));
        }

        return new DashboardTrendDto(labels, created, completed);
    }

    private static int CompletionPercentOf(int total, int completed)
        => total == 0 ? 0 : (int)Math.Round(completed * 100d / total);

    private async Task<IReadOnlyList<MemberWorkloadDto>> GetWorkloadAsync(int? projectId, CancellationToken cancellationToken)
    {
        var rows = await _unitOfWork.Repository<TaskAssignee>().Query(true)
            .Where(a => !a.Task.IsArchived
                        && a.Task.CompletedAt == null
                        && (projectId == null || a.Task.Column.Board.ProjectId == projectId))
            .Select(a => new { a.UserId, a.User.FirstName, a.User.LastName, a.User.UserName, a.User.Email })
            .ToListAsync(cancellationToken);

        var grouped = rows
            .GroupBy(r => r.UserId)
            .Select(g =>
            {
                var first = g.First();
                var name = $"{first.FirstName} {first.LastName}".Trim();
                if (string.IsNullOrWhiteSpace(name))
                    name = first.UserName ?? first.Email ?? g.Key;

                return new { UserId = g.Key, Name = name, Count = g.Count() };
            })
            .OrderByDescending(x => x.Count)
            .Take(6)
            .ToList();

        var max = grouped.Count == 0 ? 0 : grouped.Max(g => g.Count);

        return grouped
            .Select(g => new MemberWorkloadDto(
                g.UserId,
                g.Name,
                g.Count,
                max == 0 ? 0 : (int)Math.Round(g.Count * 100d / max)))
            .ToList();
    }

    private async Task<int> CountActiveProjectsAsync(int? projectId, CancellationToken cancellationToken)
    {
        if (projectId.HasValue)
            return 1;

        return await _projectRepository.Query(true).CountAsync(p => !p.IsArchived, cancellationToken);
    }

    private async Task<int> CountActiveSprintsAsync(int? projectId, DateOnly today, CancellationToken cancellationToken)
        => await _sprintRepository.Query(true)
            .CountAsync(s => (projectId == null || s.ProjectId == projectId)
                             && s.StartDate <= today && s.EndDate >= today, cancellationToken);

    private async Task<int> CountUpcomingMilestonesAsync(int? projectId, DateOnly today, CancellationToken cancellationToken)
        => await _milestoneRepository.Query(true)
            .CountAsync(m => (projectId == null || m.ProjectId == projectId)
                             && m.MilestoneDate >= today
                             && m.Status != "Completed" && m.Status != "Cancelled", cancellationToken);
}
