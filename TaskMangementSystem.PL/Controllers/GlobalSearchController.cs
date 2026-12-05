
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.Interfaces;
using TaskMangementSystem.PL.Services;

namespace TaskMangementSystem.PL.Controllers;

[Authorize]
public class GlobalSearchController : Controller
{
    private readonly IGlobalSearchService _search;
    private readonly ICurrentUserService _currentUser;
    private readonly ICurrentWorkspace _currentWorkspace;

    public GlobalSearchController(
        IGlobalSearchService search,
        ICurrentUserService currentUser,
        ICurrentWorkspace currentWorkspace)
    {
        _search = search;
        _currentUser = currentUser;
        _currentWorkspace = currentWorkspace;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? keyword)
    {
        var userId = _currentUser.UserId;

        if (string.IsNullOrWhiteSpace(userId))
            return Challenge();

        var workspace = await _currentWorkspace.GetAsync();

        if (workspace == null)
            return RedirectToAction("Switch", "Workspace");

        var results = await _search.SearchAsync(
            userId,
            keyword,
            workspace.Id);

        ViewBag.Keyword = keyword?.Trim();

        return View(results);
    }
}
