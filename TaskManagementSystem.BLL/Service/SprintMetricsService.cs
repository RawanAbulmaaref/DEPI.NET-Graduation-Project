using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.BLL.DTOs.Planning;
using TaskManagementSystem.BLL.Service.Interfaces;
using TaskManagementSystem.DAL.Interfaces;

namespace TaskManagementSystem.BLL.Service;

public class SprintMetricsService : ISprintMetricsService
{
    private const int MaxBurndownDays = 180;

    private readonly ISprintRepository _sprintRepository;
    private readonly ITaskItemRepository _taskRepository;

    public SprintMetricsService(ISprintRepository sprintRepository, ITaskItemRepository taskRepository)
    {
        _sprintRepository = sprintRepository;
        _taskRepository = taskRepository;
    }

    public async Task<BurndownDto?> GetBurndownAsync(int sprintId, CancellationToken cancellationToken = default)
    {
        var sprint = await _sprintRepository.GetByIdAsync(sprintId);
        if (sprint == null)
            return null;

        var tasks = await _taskRepository.Query(true)
            .Where(t => t.SprintId == sprintId && !t.IsArchived)
            .Select(t => new { t.EstimatedHours, t.CompletedAt })
            .ToListAsync(cancellationToken);

        var totalHours = Math.Round(tasks.Sum(t => t.EstimatedHours ?? 0), 2);
        var completedHours = Math.Round(tasks.Where(t => t.CompletedAt != null).Sum(t => t.EstimatedHours ?? 0), 2);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var lastDay = sprint.EndDate;
        if (lastDay.DayNumber - sprint.StartDate.DayNumber > MaxBurndownDays)
            lastDay = sprint.StartDate.AddDays(MaxBurndownDays);

        var span = Math.Max(1, sprint.EndDate.DayNumber - sprint.StartDate.DayNumber);
        var points = new List<BurndownPointDto>();

        for (var day = sprint.StartDate; day <= lastDay; day = day.AddDays(1))
        {
            var elapsed = day.DayNumber - sprint.StartDate.DayNumber;
            var ideal = totalHours * (1 - (double)elapsed / span);

            double? actual = null;
            if (day <= today)
            {
                var remaining = tasks
                    .Where(t => t.CompletedAt == null || DateOnly.FromDateTime(t.CompletedAt.Value) > day)
                    .Sum(t => t.EstimatedHours ?? 0);
                actual = Math.Round(remaining, 2);
            }

            points.Add(new BurndownPointDto(day, Math.Round(Math.Max(0, ideal), 2), actual));
        }

        var state = sprint.EndDate < today ? "Completed" : sprint.StartDate > today ? "Planned" : "Active";
        return new BurndownDto(sprint.Id, sprint.Name, sprint.StartDate, sprint.EndDate, totalHours, completedHours, state, points);
    }

    public async Task<VelocityDto> GetVelocityAsync(int projectId, int sprintCount = 6, CancellationToken cancellationToken = default)
    {
        var sprints = await _sprintRepository.GetByProjectAsync(projectId);
        if (sprints.Count == 0)
            return new VelocityDto(projectId, Array.Empty<VelocityPointDto>(), 0, 0);

        var tasks = await _taskRepository.Query(true)
            .Where(t => t.Column.Board.ProjectId == projectId && t.SprintId != null && !t.IsArchived)
            .Select(t => new { t.SprintId, t.EstimatedHours, t.CompletedAt })
            .ToListAsync(cancellationToken);

        var selected = sprints
            .OrderByDescending(s => s.EndDate)
            .Take(Math.Max(1, sprintCount))
            .OrderBy(s => s.EndDate)
            .ToList();

        var points = new List<VelocityPointDto>();
        foreach (var sprint in selected)
        {
            var sprintTasks = tasks.Where(t => t.SprintId == sprint.Id).ToList();
            var completed = sprintTasks
                .Where(t => t.CompletedAt != null
                            && DateOnly.FromDateTime(t.CompletedAt.Value) >= sprint.StartDate
                            && DateOnly.FromDateTime(t.CompletedAt.Value) <= sprint.EndDate)
                .ToList();

            points.Add(new VelocityPointDto(
                sprint.Id,
                sprint.Name,
                sprint.EndDate,
                completed.Count,
                Math.Round(completed.Sum(t => t.EstimatedHours ?? 0), 2),
                Math.Round(sprintTasks.Sum(t => t.EstimatedHours ?? 0), 2)));
        }

        var averageHours = points.Count == 0 ? 0 : Math.Round(points.Average(p => p.CompletedHours), 2);
        var averageTasks = points.Count == 0 ? 0 : Math.Round(points.Average(p => (double)p.CompletedTasks), 2);

        return new VelocityDto(projectId, points, averageHours, averageTasks);
    }
}
