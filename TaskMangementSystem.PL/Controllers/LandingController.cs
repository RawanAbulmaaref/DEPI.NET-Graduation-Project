
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TaskMangementSystem.PL.Controllers
{
    [AllowAnonymous]
    public class LandingController : Controller
    {
        public IActionResult Index()
        {
            // Signed-in users go straight to the app
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            return View();
        }
    }
}