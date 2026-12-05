
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;

namespace TaskMangementSystem.PL.Controllers;

[Authorize]
public class BoardColumnController : Controller
{
    private readonly IBoardColumnService _service;

    public BoardColumnController(IBoardColumnService service)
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

        var columns = await _service.GetByBoardAsync(UserId, boardId);

        ViewBag.BoardId = boardId;

        return View(columns);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BoardColumnFormDto form)
    {
        var result = await _service.CreateAsync(UserId, form);

        if (!result.Succeeded)
            TempData["Error"] = result.Error;
        else
            TempData["Success"] = "Column created successfully.";

        return RedirectToAction(
            nameof(Index),
            new { boardId = form.BoardId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(
        int columnId,
        BoardColumnFormDto form)
    {
        var result = await _service.UpdateAsync(
            UserId, columnId, form);

        if (!result.Succeeded)
            TempData["Error"] = result.Error;
        else
            TempData["Success"] = "Column updated successfully.";

        return RedirectToAction(
            nameof(Index),
            new { boardId = form.BoardId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(
        int columnId,
        int boardId)
    {
        var result = await _service.DeleteAsync(UserId, columnId);

        if (!result.Succeeded)
            TempData["Error"] = result.Error;
        else
            TempData["Success"] = "Column deleted successfully.";

        return RedirectToAction(
            nameof(Index),
            new { boardId });
    }
}
