using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.Service.Interfaces;
using TaskMangementSystem.PL.Services;

namespace TaskMangementSystem.PL.Controllers;

// Frappe Gantt view: the page plus the JSON the widget draws
public class GanttController : Controller
{
    private readonly IGanttService _ganttService;
    private readonly ILookupService _lookupService;

    public GanttController(IGanttService ganttService, ILookupService lookupService)
    {
        _ganttService = ganttService;
        _lookupService = lookupService;
    }

    public async Task<IActionResult> Index(int? projectId, CancellationToken cancellationToken)
    {
        var resolvedProjectId = projectId ?? await _lookupService.GetDefaultProjectIdAsync(cancellationToken);
        var chart = resolvedProjectId.HasValue
            ? await _ganttService.GetChartAsync(resolvedProjectId.Value, cancellationToken)
            : null;

        ViewData["ActiveNav"] = "gantt";
        ViewData["Section"] = "Planning";
        ViewData["Title"] = "Project timeline";
        ViewData["ProjectId"] = resolvedProjectId;
        ViewData["Projects"] = await _lookupService.GetProjectsAsync(cancellationToken);

        return View(chart);
    }

    // Shape Frappe Gantt expects: id, name, start, end, progress, dependencies, custom_class
    [HttpGet]
    public async Task<IActionResult> Data(int? projectId, CancellationToken cancellationToken)
    {
        var resolvedProjectId = projectId ?? await _lookupService.GetDefaultProjectIdAsync(cancellationToken);
        if (!resolvedProjectId.HasValue)
            return Json(new { projectName = string.Empty, bars = Array.Empty<object>() });

        var chart = await _ganttService.GetChartAsync(resolvedProjectId.Value, cancellationToken);
        if (chart == null)
            return Json(new { projectName = string.Empty, bars = Array.Empty<object>() });

        return Json(new
        {
            projectName = chart.ProjectName,
            viewStart = chart.ViewStart,
            viewEnd = chart.ViewEnd,
            criticalPath = chart.CriticalPath.ToArray(),
            bars = chart.AllBars.Select(bar => new
            {
                id = bar.Id,
                name = bar.Name,
                start = bar.Start,
                end = bar.End,
                progress = bar.Progress,
                dependencies = bar.Dependencies,
                custom_class = bar.CustomClass,
                priority = bar.Priority,
                status = bar.Status,
            }).ToArray(),
        });
    }
}
