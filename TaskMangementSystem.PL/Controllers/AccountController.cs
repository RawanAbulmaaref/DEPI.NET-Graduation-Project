using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Seed;
using TaskManagementSystem.Domain.Entities;
using TaskMangementSystem.PL.ViewModels;

namespace TaskManagementSystem.PL.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IEmailService _email;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<AccountController> _logger;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IEmailService email,
            IWebHostEnvironment env,
            ILogger<AccountController> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _email = email;
            _env = env;
            _logger = logger;
        }

        // ---------------------------------------------------------------- Register

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Register()
        {
            // An already signed-in user has no business on the sign-up page
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            return View();
        }

        [AllowAnonymous]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var email = model.Email.Trim();
            var (firstName, lastName) = SplitFullName(model.FullName);

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FirstName = firstName,
                LastName = lastName
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (!result.Succeeded)
            {
                // Show Identity errors under the appropriate fields
                foreach (var error in result.Errors)
                {
                    var field = error.Code switch
                    {
                        var c when c.StartsWith("Password") => nameof(model.Password),

                        "DuplicateEmail" or
                        "InvalidEmail" or
                        "DuplicateUserName" or
                        "InvalidUserName" => nameof(model.Email),

                        _ => string.Empty
                    };

                    ModelState.AddModelError(field, error.Description);
                }

                return View(model);
            }

            // Give the new account a sample workspace so every screen has data.
            // Development only, and never allowed to break a sign-up that already succeeded.
            if (_env.IsDevelopment())
            {
                try
                {
                    var demoDb = HttpContext.RequestServices
                        .GetRequiredService<TaskManagementSystem.DAL.DBContext.AppDbContext>();

                    await DemoDataSeeder.SeedAsync(demoDb, user.Id);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex,
                        "Demo data seeding failed for new user {UserId}", user.Id);
                }
            }

            // The account exists but cannot sign in until the emailed link is clicked.
            // A failed send must not turn a successful sign-up into a 500: the account is
            // already created, so the visitor can ask for the link again from the login page.
            try
            {
                await SendConfirmationLinkAsync(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Could not send the confirmation email for {UserId}", user.Id);
            }

            return RedirectToAction(nameof(CheckYourEmail), new { email });
        }

        // ------------------------------------------------------- Email confirmation

        [AllowAnonymous]
        [HttpGet]
        public IActionResult CheckYourEmail(string? email)
        {
            ViewData["Email"] = email;
            return View();
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> ConfirmEmail(string? userId, string? token)
        {
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
            {
                TempData["Error"] = "That confirmation link is not valid. Please sign in to request a new one.";
                return RedirectToAction(nameof(Login));
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                TempData["Error"] = "That confirmation link is not valid. Please sign in to request a new one.";
                return RedirectToAction(nameof(Login));
            }

            if (user.EmailConfirmed)
            {
                TempData["Success"] = "Your email is already confirmed. You can sign in.";
                return RedirectToAction(nameof(Login));
            }

            var result = await _userManager.ConfirmEmailAsync(user, token);

            if (result.Succeeded)
            {
                TempData["Success"] = "Your email is confirmed. You can sign in now.";
                TempData["ConfirmedEmail"] = user.Email;
            }
            else
            {
                TempData["Error"] = "That confirmation link has expired or was already used. Sign in and we'll send you a new one.";
            }

            return RedirectToAction(nameof(Login));
        }

        [AllowAnonymous]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendConfirmation(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return RedirectToAction(nameof(Login));

            var user = await _userManager.FindByEmailAsync(email.Trim());

            // Same answer whether the address exists, is already confirmed or is brand new,
            // so this page can't be used to find out who has an account
            if (user != null && user.AccountStatus == "Active" && !user.EmailConfirmed)
            {
                try
                {
                    await SendConfirmationLinkAsync(user);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex,
                        "Could not resend the confirmation email for {UserId}", user.Id);
                }
            }

            TempData["Success"] = "If that address still needs confirming, a new link is on its way. Check your inbox.";
            return RedirectToAction(nameof(Login));
        }

        // ---------------------------------------------------------------- Login

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            ViewData["ReturnUrl"] = returnUrl;

            // Arriving from a confirmation link: fill the email in for them
            return View(new LoginViewModel
            {
                Email = TempData["ConfirmedEmail"] as string ?? string.Empty
            });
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

            var user = await _userManager.FindByEmailAsync(model.Email.Trim());

            // One message for "no such account" and "account suspended", so the page
            // never tells a stranger which emails exist
            if (user == null || user.AccountStatus != "Active")
            {
                ModelState.AddModelError(string.Empty, "Invalid email or password.");
                return View(model);
            }

            // lockoutOnFailure: true -> five wrong passwords lock the account for 15 minutes
            var result = await _signInManager.PasswordSignInAsync(
                user,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: true);

            if (result.Succeeded)
            {
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);

                return RedirectToAction("Index", "Home");
            }

            if (result.IsNotAllowed)
            {
                // The password was right, but the email address was never confirmed
                ViewData["NeedsConfirmation"] = true;
                ViewData["UnconfirmedEmail"] = user.Email;

                ModelState.AddModelError(
                    string.Empty,
                    "Please confirm your email address before signing in. Check your inbox, or send the link again below.");

                return View(model);
            }

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Too many failed attempts. This account is locked for 15 minutes.");

                return View(model);
            }

            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }

        [Authorize]
        [HttpGet]
        public IActionResult AccessDenied() => View();

        // --------------------------------------------------------------- helpers

        // Builds the confirmation link and hands it to the email service.
        // The token is single use and expires on its own.
        private async Task SendConfirmationLinkAsync(ApplicationUser user)
        {
            if (string.IsNullOrWhiteSpace(user.Email))
                return;

            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);

            var link = Url.Action(
                nameof(ConfirmEmail),
                "Account",
                new { userId = user.Id, token },
                Request.Scheme)!;

            await _email.SendAsync(
                user.Email,
                "Confirm your TaskFlow email",
                $"Hi {user.FirstName},\n\n" +
                "Welcome to TaskFlow. Confirm your email address to activate your account:\n\n" +
                $"{link}\n\n" +
                "If you did not create this account, you can ignore this email.");
        }

        private static (string First, string Last) SplitFullName(string fullName)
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
    }
}
