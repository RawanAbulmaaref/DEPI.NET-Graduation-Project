
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TaskMangementSystem.PL.Controllers
{
    [AllowAnonymous]
    public class LandingController : Controller
    {
        public IActionResult Index() => View();
    }
}