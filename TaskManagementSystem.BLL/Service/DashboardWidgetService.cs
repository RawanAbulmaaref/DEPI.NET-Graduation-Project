using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class DashboardWidgetService : IDashboardWidgetService
{
    private readonly IDashboardWidgetRepository _widgets;
    private readonly IUnitOfWork _uow;

    public DashboardWidgetService(IDashboardWidgetRepository widgets, IUnitOfWork uow)
    {
        _widgets = widgets;
        _uow = uow;
    }

    public async Task<IReadOnlyList<DashboardWidgetDto>> GetMyWidgetsAsync(string userId)
    {
        if (!await _widgets.HasAnyAsync(userId))
        {
            await CreateDefaultsAsync(userId);
            await _uow.SaveChangesAsync();
        }

        var items = await _widgets.GetByUserAsync(userId);
        return items.Select(w => new DashboardWidgetDto
        {
            Id = w.Id,
            WidgetType = w.WidgetType,
            DisplayPosition = w.DisplayPosition,
            IsVisible = w.IsVisible
        }).ToList();
    }

    public async Task<ServiceResult> SaveLayoutAsync(string userId, IReadOnlyList<DashboardWidgetLayoutItemDto> layout)
    {
        if (layout == null || layout.Count == 0)
            return ServiceResult.Fail("Nothing to save.");
        if (layout.Any(i => !DashboardWidgetTypes.All.Contains(i.WidgetType)))
            return ServiceResult.Fail("One of the widgets is not supported.");
        if (layout.Select(i => i.WidgetType).Distinct().Count() != layout.Count)
            return ServiceResult.Fail("A widget appears more than once.");

        var existing = (await _widgets.GetByUserAsync(userId)).ToDictionary(w => w.WidgetType);

        var position = 0;
        foreach (var item in layout)
        {
            position++;
            if (existing.TryGetValue(item.WidgetType, out var widget))
            {
                widget.DisplayPosition = position;
                widget.IsVisible = item.IsVisible;
                _widgets.Update(widget);
            }
            else
            {
                await _widgets.AddAsync(new DashboardWidget
                {
                    UserId = userId,
                    WidgetType = item.WidgetType,
                    DisplayPosition = position,
                    IsVisible = item.IsVisible
                });
            }
        }

        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> ResetAsync(string userId)
    {
        foreach (var widget in await _widgets.GetByUserAsync(userId))
            _widgets.Remove(widget);

        await _uow.SaveChangesAsync();   // delete first, so the unique (UserId, WidgetType) index is free
        await CreateDefaultsAsync(userId);
        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private async Task CreateDefaultsAsync(string userId)
    {
        var position = 0;
        foreach (var type in DashboardWidgetTypes.All)
        {
            position++;
            await _widgets.AddAsync(new DashboardWidget
            {
                UserId = userId,
                WidgetType = type,
                DisplayPosition = position,
                IsVisible = true
            });
        }
    }
}
