
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;

using TaskManagementSystem.Domain.Entities;
using TaskManagementSystem.DAL.Seed;
using TaskMangementSystem.PL.ViewModels;

namespace TaskManagementSystem.PL.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IConfiguration _config;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IConfiguration config)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _config = config;
        }

        // Public Register Page
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Register() => View();

        [AllowAnonymous]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // Split full name into first and last name
            var (firstName, lastName) = SplitFullName(model.FullName);

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FirstName = firstName,
                LastName = lastName
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                // Check whether the registering email is the system admin email
                var adminEmail = _config["SystemAdmin:Email"];

                if (!string.IsNullOrWhiteSpace(adminEmail) &&
                    string.Equals(
                        adminEmail.Trim(),
                        model.Email.Trim(),
                        StringComparison.OrdinalIgnoreCase))
                {
                    await _userManager.AddToRoleAsync(
                        user,
                        SystemRoles.SystemAdmin);
                }

                // Sign in after assigning the admin role
                await _signInManager.SignInAsync(
                    user,
                    isPersistent: false);

                // Give the new account a sample workspace so every screen has data
                var demoDb = HttpContext.RequestServices
                    .GetRequiredService<TaskManagementSystem.DAL.DBContext.AppDbContext>();
                await DemoDataSeeder.SeedAsync(demoDb, user.Id);

                return RedirectToAction("Index", "Home");
            }

            // Show Identity errors under the appropriate fields
            foreach (var error in result.Errors)
            {
                var field = error.Code switch
                {
                    var c when c.StartsWith("Password") =>
                        nameof(model.Password),

                    "DuplicateEmail" or
                    "InvalidEmail" or
                    "DuplicateUserName" or
                    "InvalidUserName" =>
                        nameof(model.Email),

                    _ => string.Empty
                };

                ModelState.AddModelError(field, error.Description);
            }

            return View(model);
        }

        // Public Login Page
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [AllowAnonymous]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            LoginViewModel model,
            string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.FindByEmailAsync(model.Email);

            if (user != null && user.AccountStatus == "Active")
            {
                var result = await _signInManager.PasswordSignInAsync(
                    user,
                    model.Password,
                    model.RememberMe,
                    lockoutOnFailure: false);

                if (result.Succeeded)
                {
                    if (!string.IsNullOrEmpty(returnUrl) &&
                        Url.IsLocalUrl(returnUrl))
                    {
                        return Redirect(returnUrl);
                    }

                    return RedirectToAction("Index", "Home");
                }
            }

            ModelState.AddModelError(
                string.Empty,
                "Invalid email or password.");

            return View(model);
        }

        // Logout requires authentication
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login");
        }

        private static (string First, string Last) SplitFullName(
            string fullName)
        {
            var parts = fullName.Split(
                ' ',
                2,
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries);

            return (
                parts[0],
                parts.Length > 1 ? parts[1] : string.Empty
            );
        }

        [Authorize]
        [HttpGet]
        public IActionResult AccessDenied() => View();
    }
}
