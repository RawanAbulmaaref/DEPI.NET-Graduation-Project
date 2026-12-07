using TaskManagementSystem.BLL.Common;
using TaskManagementSystem.BLL.DTOs.Dashboard;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;
using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Service;

public class DashboardWidgetService : IDashboardWidgetService
{
    // The widgets a new user starts with, in display order
    private static readonly (string Type, string Title, string Description)[] DefaultWidgets =
    {
        ("ProjectProgress", "Project progress", "Progress bars for the active projects."),
        ("MyTasks", "My tasks", "The tasks assigned to you, today and upcoming."),
        ("TeamWorkload", "Team workload", "Open task load for each team member."),
        ("TasksByStatus", "Tasks by status", "Pie chart of the tasks in each column."),
        ("OverdueTasks", "Overdue tasks", "Tasks past their due date."),
        ("TimeTracked", "Time tracked", "Logged hours against the estimate."),
        ("Velocity", "Sprint velocity", "Completed hours for the last sprints."),
    };

    private readonly IUnitOfWork _unitOfWork;
    private readonly IDashboardWidgetRepository _widgetRepository;

    public DashboardWidgetService(IUnitOfWork unitOfWork, IDashboardWidgetRepository widgetRepository)
    {
        _unitOfWork = unitOfWork;
        _widgetRepository = widgetRepository;
    }

    public async Task<IReadOnlyList<DashboardWidgetDto>> GetOrCreateForUserAsync(string userId, CancellationToken cancellationToken = default)
    {
        var widgets = await _widgetRepository.GetByUserAsync(userId);
        if (widgets.Count > 0)
            return widgets.Select(Map).ToList();

        if (string.IsNullOrWhiteSpace(userId))
            return BuildDefaults();

        var position = 0;
        foreach (var (type, _, _) in DefaultWidgets)
        {
            await _widgetRepository.AddAsync(new DashboardWidget
            {
                UserId = userId,
                WidgetType = type,
                DisplayPosition = position++,
                IsVisible = true,
            });
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var created = await _widgetRepository.GetByUserAsync(userId);
        return created.Select(Map).ToList();
    }

    public async Task<ServiceResult> SaveLayoutAsync(string userId, IReadOnlyList<DashboardWidgetInputDto> widgets, CancellationToken cancellationToken = default)
    {
        var existing = await _widgetRepository.GetByUserAsync(userId);
        if (existing.Count == 0)
            return ServiceResult.Failure("There are no widgets to save yet.");

        foreach (var input in widgets)
        {
            var tracked = await _widgetRepository.GetForUserAsync(input.Id, userId);
            if (tracked == null)
                continue;

            tracked.DisplayPosition = input.DisplayPosition;
            tracked.IsVisible = input.IsVisible;
            _widgetRepository.Update(tracked);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> SetVisibilityAsync(string userId, int widgetId, bool isVisible, CancellationToken cancellationToken = default)
    {
        var widget = await _widgetRepository.GetForUserAsync(widgetId, userId);
        if (widget == null)
            return ServiceResult.Failure("That widget was not found.");

        widget.IsVisible = isVisible;
        _widgetRepository.Update(widget);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> ResetAsync(string userId, CancellationToken cancellationToken = default)
    {
        var existing = await _widgetRepository.GetByUserAsync(userId);
        foreach (var widget in existing)
            _widgetRepository.Remove(widget);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var position = 0;
        foreach (var (type, _, _) in DefaultWidgets)
        {
            await _widgetRepository.AddAsync(new DashboardWidget
            {
                UserId = userId,
                WidgetType = type,
                DisplayPosition = position++,
                IsVisible = true,
            });
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    private static IReadOnlyList<DashboardWidgetDto> BuildDefaults()
        => DefaultWidgets
            .Select((w, index) => new DashboardWidgetDto(0, w.Type, w.Title, w.Description, index, true))
            .ToList();

    private static DashboardWidgetDto Map(DashboardWidget widget)
    {
        var meta = DefaultWidgets.FirstOrDefault(w => w.Type == widget.WidgetType);
        var title = string.IsNullOrWhiteSpace(meta.Title) ? widget.WidgetType : meta.Title;
        var description = meta.Description ?? string.Empty;

        return new DashboardWidgetDto(widget.Id, widget.WidgetType, title, description, widget.DisplayPosition, widget.IsVisible);
    }
}
