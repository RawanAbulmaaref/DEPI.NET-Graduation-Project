using System.Globalization;
using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.BLL.DTOs.Planning;
using TaskManagementSystem.BLL.Service.Interfaces;
using TaskManagementSystem.DAL.Interfaces;

namespace TaskManagementSystem.BLL.Service;

public class GanttService : IGanttService
{
    private readonly ITaskItemRepository _taskRepository;
    private readonly ITaskDependencyRepository _dependencyRepository;
    private readonly IMilestoneRepository _milestoneRepository;
    private readonly IProjectRepository _projectRepository;

    public GanttService(
        ITaskItemRepository taskRepository,
        ITaskDependencyRepository dependencyRepository,
        IMilestoneRepository milestoneRepository,
        IProjectRepository projectRepository)
    {
        _taskRepository = taskRepository;
        _dependencyRepository = dependencyRepository;
        _milestoneRepository = milestoneRepository;
        _projectRepository = projectRepository;
    }

    public async Task<GanttChartDto?> GetChartAsync(int projectId, CancellationToken cancellationToken = default)
    {
        var project = await _projectRepository.GetByIdAsync(projectId);
        if (project == null)
            return null;

        var rows = await _taskRepository.Query(true)
            .Where(t => t.Column.Board.ProjectId == projectId && !t.IsArchived)
            .Select(t => new
            {
                t.Id,
                t.Title,
                t.StartDate,
                t.DueDate,
                t.CompletedAt,
                t.CreatedAt,
                t.Priority,
                ColumnName = t.Column.Name,
                ChecklistTotal = t.ChecklistItems.Count,
                ChecklistDone = t.ChecklistItems.Count(c => c.IsCompleted),
            })
            .ToListAsync(cancellationToken);

        var dependencies = await _dependencyRepository.GetByProjectAsync(projectId);
        var milestones = await _milestoneRepository.GetByProjectAsync(projectId);

        var knownTaskIds = rows.Select(r => r.Id).ToHashSet();
        var links = dependencies
            .Where(d => knownTaskIds.Contains(d.SuccessorTaskId) && knownTaskIds.Contains(d.PredecessorTaskId))
            .ToList();

        var criticalPath = CriticalPathCalculator.Calculate(
            rows.Select(r => new CriticalPathCalculator.Node(
                r.Id,
                ResolveStart(r.StartDate, r.CreatedAt),
                ResolveEnd(r.StartDate, r.DueDate, r.CreatedAt),
                r.CompletedAt != null)).ToList(),
            links.Select(l => (l.PredecessorTaskId, l.SuccessorTaskId)).ToList());

        var bars = new List<GanttTaskDto>();
        foreach (var row in rows)
        {
            var start = ResolveStart(row.StartDate, row.CreatedAt);
            var end = ResolveEnd(row.StartDate, row.DueDate, row.CreatedAt);
            var predecessors = links
                .Where(l => l.SuccessorTaskId == row.Id)
                .Select(l => l.PredecessorTaskId.ToString(CultureInfo.InvariantCulture))
                .ToList();

            var progress = row.CompletedAt != null
                ? 100
                : row.ChecklistTotal > 0
                    ? (int)Math.Round(row.ChecklistDone * 100d / row.ChecklistTotal)
                    : 0;

            var customClass = criticalPath.Contains(row.Id) && row.CompletedAt == null ? "critical" : string.Empty;

            bars.Add(new GanttTaskDto(
                row.Id.ToString(CultureInfo.InvariantCulture),
                row.Title,
                start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                end.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                progress,
                string.Join(',', predecessors),
                customClass,
                row.Priority,
                row.ColumnName));
        }

        var milestoneBars = milestones
            .Select(m => new GanttTaskDto(
                $"m{m.Id}",
                m.Name,
                m.MilestoneDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                m.MilestoneDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                m.Status == "Completed" ? 100 : 0,
                string.Empty,
                "milestone",
                string.Empty,
                m.Status))
            .ToList();

        var allDates = bars.Select(b => b.Start).Concat(bars.Select(b => b.End))
            .Concat(milestoneBars.Select(b => b.Start))
            .OrderBy(d => d, StringComparer.Ordinal)
            .ToList();

        return new GanttChartDto(
            project.Id,
            project.Name,
            allDates.FirstOrDefault(),
            allDates.LastOrDefault(),
            bars,
            milestoneBars,
            links.Select(l => new GanttDependencyDto(l.SuccessorTaskId, l.PredecessorTaskId, l.DependencyType, l.LagMinutes)).ToList(),
            criticalPath.Select(id => id.ToString(CultureInfo.InvariantCulture)).ToList());
    }

    private static DateOnly ResolveStart(DateTime? startDate, DateTime createdAt)
        => DateOnly.FromDateTime(startDate ?? createdAt);

    private static DateOnly ResolveEnd(DateTime? startDate, DateTime? dueDate, DateTime createdAt)
    {
        var start = ResolveStart(startDate, createdAt);
        var end = dueDate.HasValue ? DateOnly.FromDateTime(dueDate.Value) : start.AddDays(1);
        return end < start ? start : end;
    }
}

// Longest chain of dependent tasks: the bars highlighted as the critical path
internal static class CriticalPathCalculator
{
    internal record Node(int Id, DateOnly Start, DateOnly End, bool IsCompleted)
    {
        public int DurationDays => Math.Max(1, End.DayNumber - Start.DayNumber + 1);
    }

    internal static IReadOnlyList<int> Calculate(IReadOnlyList<Node> nodes, IReadOnlyList<(int Predecessor, int Successor)> links)
    {
        if (nodes.Count == 0 || links.Count == 0)
            return Array.Empty<int>();

        var byId = nodes.ToDictionary(n => n.Id);
        var predecessorsOf = nodes.ToDictionary(n => n.Id, _ => new List<int>());
        foreach (var link in links)
        {
            if (byId.ContainsKey(link.Predecessor) && byId.ContainsKey(link.Successor))
                predecessorsOf[link.Successor].Add(link.Predecessor);
        }

        var finish = new Dictionary<int, int>();
        var onStack = new HashSet<int>();

        int FinishOf(int id)
        {
            if (finish.TryGetValue(id, out var cached))
                return cached;

            // Dependency cycles are rejected when the link is created; guard anyway
            if (!onStack.Add(id))
                return byId[id].DurationDays;

            var longest = 0;
            foreach (var predecessor in predecessorsOf[id])
                longest = Math.Max(longest, FinishOf(predecessor));

            onStack.Remove(id);
            var value = longest + byId[id].DurationDays;
            finish[id] = value;
            return value;
        }

        foreach (var node in nodes)
            FinishOf(node.Id);

        var endId = finish.OrderByDescending(kv => kv.Value).Select(kv => kv.Key).First();
        var path = new List<int> { endId };
        var current = endId;

        while (predecessorsOf[current].Count > 0)
        {
            var next = predecessorsOf[current]
                .OrderByDescending(id => finish.TryGetValue(id, out var f) ? f : 0)
                .First();
            if (path.Contains(next))
                break;

            path.Add(next);
            current = next;
        }

        path.Reverse();
        return path;
    }
}
