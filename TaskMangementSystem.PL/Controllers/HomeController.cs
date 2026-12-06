using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskMangementSystem.PL.Models;
using TaskMangementSystem.PL.Services;

namespace TaskMangementSystem.PL.Controllers
{
    // Everything here needs a signed-in user; anonymous users are sent to /Account/Login
    [Authorize]
    public class HomeController : Controller
    {
        private readonly ICurrentWorkspace _current;

        public HomeController(ICurrentWorkspace current)
        {
            _current = current;
        }

        public async Task<IActionResult> Index()
        {
            // No workspace picked yet (or the saved one is no longer valid): let the user choose
            if (await _current.GetAsync() == null)
                return RedirectToAction("Switch", "Workspace");

            return View();
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}