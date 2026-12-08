namespace TaskManagementSystem.BLL.DTOs.Planning;

// Shape the Frappe Gantt widget reads: id, name, start, end, progress, dependencies, custom_class
public record GanttTaskDto(
    string Id,
    string Name,
    string Start,
    string End,
    int Progress,
    string Dependencies,
    string CustomClass,
    string Priority,
    string Status)
{
    public bool IsCritical => CustomClass.Contains("critical", StringComparison.Ordinal);
}

public record GanttChartDto(
    int ProjectId,
    string ProjectName,
    string? ViewStart,
    string? ViewEnd,
    IReadOnlyList<GanttTaskDto> Tasks,
    IReadOnlyList<GanttTaskDto> Milestones,
    IReadOnlyList<GanttDependencyDto> Dependencies,
    IReadOnlyList<string> CriticalPath)
{
    // Frappe Gantt takes one flat array, so milestones are appended as zero length bars
    public IReadOnlyList<GanttTaskDto> AllBars => Tasks.Concat(Milestones).ToList();

    public bool HasTasks => Tasks.Count > 0;
}

public record GanttDependencyDto(int SuccessorTaskId, int PredecessorTaskId, string DependencyType, int LagMinutes);
