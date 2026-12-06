using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Seed;
using TaskMangementSystem.PL.Services;
using TaskMangementSystem.PL.ViewModels;

namespace TaskMangementSystem.PL.Controllers
{
    public class WebhookController : ProjectScopedController
    {
        private const string Permission = PermissionNames.AutomationManage;
        private readonly IWebhookService _webhooks;

        public WebhookController(IWebhookService webhooks,
                                 IProjectPickerService picker,
                                 IPermissionChecker permissions,
                                 ICurrentWorkspace current,
                                 ICurrentUserService currentUser)
            : base(picker, permissions, current, currentUser)
        {
            _webhooks = webhooks;
        }

        public async Task<IActionResult> Index(int? projectId)
        {
            var vm = await BuildScopeAsync<WebhookIndexViewModel>(Permission, projectId);
            if (vm == null) return ToWorkspacePicker();

            if (vm.ProjectId.HasValue)
                vm.Webhooks = await _webhooks.GetByProjectAsync(UserId, vm.ProjectId.Value);

            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> Create(int projectId)
        {
            var vm = await BuildFormAsync(projectId, null, new WebhookFormDto { ProjectId = projectId });
            if (vm == null) return Denied();
            return View("Form", vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(Prefix = "Form")] WebhookFormDto form)
        {
            var result = await _webhooks.CreateAsync(UserId, form);
            if (result.Succeeded)
            {
                TempData["Success"] = "Webhook created.";
                return RedirectToAction(nameof(Index), new { projectId = form.ProjectId });
            }

            AddError(result, "Form");
            var vm = await BuildFormAsync(form.ProjectId, null, form);
            if (vm == null) return Denied();
            return View("Form", vm);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var webhook = await _webhooks.GetAsync(UserId, id);
            if (webhook == null) return Denied();

            var form = new WebhookFormDto
            {
                ProjectId = webhook.ProjectId,
                Name = webhook.Name,
                TargetUrl = webhook.TargetUrl,
                IsActive = webhook.IsActive,
                Events = webhook.Events
            };

            var vm = await BuildFormAsync(webhook.ProjectId, id, form);
            if (vm == null) return Denied();
            return View("Form", vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind(Prefix = "Form")] WebhookFormDto form)
        {
            var result = await _webhooks.UpdateAsync(UserId, id, form);
            if (result.Succeeded)
            {
                TempData["Success"] = "Webhook saved.";
                return RedirectToAction(nameof(Index), new { projectId = form.ProjectId });
            }

            AddError(result, "Form");
            var vm = await BuildFormAsync(form.ProjectId, id, form);
            if (vm == null) return Denied();
            return View("Form", vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Toggle(int id, bool active, int projectId)
            => Done(await _webhooks.SetActiveAsync(UserId, id, active),
                    active ? "Webhook activated." : "Webhook paused.", nameof(Index), new { projectId });

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, int projectId)
            => Done(await _webhooks.DeleteAsync(UserId, id), "Webhook deleted.", nameof(Index), new { projectId });

        private async Task<WebhookFormViewModel?> BuildFormAsync(int projectId, int? webhookId, WebhookFormDto form)
        {
            var scope = await BuildScopeAsync<WebhookIndexViewModel>(Permission, projectId);
            if (scope == null || scope.Projects.All(p => p.Id != projectId)) return null;

            return new WebhookFormViewModel
            {
                WebhookId = webhookId,
                WorkspaceName = scope.WorkspaceName,
                ProjectName = scope.Projects.First(p => p.Id == projectId).Name,
                Form = form
            };
        }

        private IActionResult Denied()
        {
            TempData["Error"] = "You can't open this. It may not exist, or you may not have permission.";
            return RedirectToAction(nameof(Index));
        }
    }
}
