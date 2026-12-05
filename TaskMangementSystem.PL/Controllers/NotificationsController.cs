
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.Interfaces;
using TaskMangementSystem.PL.ViewModels;

namespace TaskMangementSystem.PL.Controllers;

[Authorize]
public class NotificationsController : Controller
{
    private readonly INotificationService _notifications;
    private readonly ICurrentUserService _currentUser;

    public NotificationsController(
        INotificationService notifications,
        ICurrentUserService currentUser)
    {
        _notifications = notifications;
        _currentUser = currentUser;
    }

    public async Task<IActionResult> Index(bool unreadOnly = false)
    {
        if (string.IsNullOrWhiteSpace(_currentUser.UserId))
            return Challenge();

        var userId = _currentUser.UserId;

        var model = new NotificationsViewModel
        {
            Notifications = await _notifications.GetByUserAsync(
                userId, unreadOnly),

            UnreadCount = await _notifications.GetUnreadCountAsync(userId),

            ShowUnreadOnly = unreadOnly
        };

        ViewData["Title"] = "Notifications";
        ViewData["Section"] = "Collaboration";

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAsRead(int id)
    {
        if (string.IsNullOrWhiteSpace(_currentUser.UserId))
            return Challenge();

        var result = await _notifications.MarkAsReadAsync(
            id, _currentUser.UserId);

        if (!result)
            return NotFound();

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllAsRead()
    {
        if (string.IsNullOrWhiteSpace(_currentUser.UserId))
            return Challenge();

        await _notifications.MarkAllAsReadAsync(_currentUser.UserId);

        return RedirectToAction(nameof(Index));
    }
}
