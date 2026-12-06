
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;

namespace TaskMangementSystem.PL.Controllers;

[Authorize]
public class SwimlaneController : Controller
{
    private readonly ISwimlaneService _service;

    public SwimlaneController(ISwimlaneService service)
    {
        _service = service;
    }

    private string UserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    [HttpGet]
    public async Task<IActionResult> Index(int boardId)
    {
        if (boardId <= 0)
            return BadRequest();

        var swimlanes = await _service.GetByBoardAsync(
            UserId, boardId);

        ViewBag.BoardId = boardId;

        return View(swimlanes);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SwimlaneFormDto form)
    {
        var result = await _service.CreateAsync(UserId, form);

        if (!result.Succeeded)
            TempData["Error"] = result.Error;
        else
            TempData["Success"] = "Swimlane created successfully.";

        return RedirectToAction(
            nameof(Index),
            new { boardId = form.BoardId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(
        int swimlaneId,
        SwimlaneFormDto form)
    {
        var result = await _service.UpdateAsync(
            UserId, swimlaneId, form);

        if (!result.Succeeded)
            TempData["Error"] = result.Error;
        else
            TempData["Success"] = "Swimlane updated successfully.";

        return RedirectToAction(
            nameof(Index),
            new { boardId = form.BoardId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(
        int swimlaneId,
        int boardId)
    {
        var result = await _service.DeleteAsync(
            UserId, swimlaneId);

        if (!result.Succeeded)
            TempData["Error"] = result.Error;
        else
            TempData["Success"] = "Swimlane deleted successfully.";

        return RedirectToAction(
            nameof(Index),
            new { boardId });
    }
}
