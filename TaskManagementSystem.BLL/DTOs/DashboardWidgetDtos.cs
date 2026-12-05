namespace TaskManagementSystem.BLL.DTOs;

public class DashboardWidgetDto
{
    public int Id { get; set; }
    public string WidgetType { get; set; } = string.Empty;
    public int DisplayPosition { get; set; }
    public bool IsVisible { get; set; }
}

// One row of the "Customize dashboard" screen. The order of the list IS the display order.
public class DashboardWidgetLayoutItemDto
{
    public string WidgetType { get; set; } = string.Empty;
    public bool IsVisible { get; set; } = true;
}
