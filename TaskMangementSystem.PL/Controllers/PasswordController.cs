using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.Domain.Entities;
using TaskMangementSystem.PL.ViewModels;

namespace TaskMangementSystem.PL.Controllers
{
    // Forgot password + Reset password. Open to anonymous users (they can't sign in, that's the point).
    [AllowAnonymous]
    public class PasswordController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailService _email;

        public PasswordController(UserManager<ApplicationUser> userManager, IEmailService email)
        {
            _userManager = userManager;
            _email = email;
        }

        [HttpGet]
        public IActionResult Forgot() => View(new ForgotPasswordViewModel());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Forgot(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _userManager.FindByEmailAsync(model.Email.Trim());
            if (user != null && user.AccountStatus == "Active")
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var link = Url.Action(nameof(Reset), "Password", new { email = user.Email, token }, Request.Scheme)!;

                await _email.SendAsync(
                    user.Email!,
                    "Reset your TaskFlow password",
                    $"Hi {user.FirstName},\n\nUse this link to choose a new password:\n{link}\n\n" +
                    "If you did not ask for this, you can ignore this email.");
            }

            // Same answer whether the email exists or not, so the page can't be used to find out who has an account
            ViewBag.Sent = true;
            ViewBag.SentEmail = model.Email.Trim();
            return View(new ForgotPasswordViewModel());
        }

        [HttpGet]
        public IActionResult Reset(string? email, string? token)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
                return RedirectToAction(nameof(Forgot));

            return View(new ResetPasswordViewModel { Email = email, Token = token });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Reset(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
                return RedirectToAction(nameof(Done)); // don't reveal that the account doesn't exist

            var result = await _userManager.ResetPasswordAsync(user, model.Token, model.Password);
            if (result.Succeeded)
                return RedirectToAction(nameof(Done));

            foreach (var error in result.Errors)
            {
                var field = error.Code.StartsWith("Password") ? nameof(model.Password) : string.Empty;
                var message = error.Code == "InvalidToken"
                    ? "This reset link is invalid or has expired. Request a new one."
                    : error.Description;
                ModelState.AddModelError(field, message);
            }

            return View(model);
        }

        [HttpGet]
        public IActionResult Done() => View();
    }
}
