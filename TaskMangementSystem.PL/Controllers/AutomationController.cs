using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Seed;
using TaskMangementSystem.PL.Services;
using TaskMangementSystem.PL.ViewModels;

namespace TaskMangementSystem.PL.Controllers
{
    public class AutomationController : ProjectScopedController
    {
        private const string Permission = PermissionNames.AutomationManage;
        private readonly IAutomationRuleService _rules;

        public AutomationController(IAutomationRuleService rules,
                                    IProjectPickerService picker,
                                    IPermissionChecker permissions,
                                    ICurrentWorkspace current,
                                    ICurrentUserService currentUser)
            : base(picker, permissions, current, currentUser)
        {
            _rules = rules;
        }

        public async Task<IActionResult> Index(int? projectId)
        {
            var vm = await BuildScopeAsync<AutomationIndexViewModel>(Permission, projectId);
            if (vm == null) return ToWorkspacePicker();

            if (vm.ProjectId.HasValue)
                vm.Rules = await _rules.GetByProjectAsync(UserId, vm.ProjectId.Value);

            return View(vm);
        }

        // ---------------------------------------------------------------- create

        [HttpGet]
        public async Task<IActionResult> Create(int projectId)
        {
            var vm = await BuildFormAsync(projectId, null, new AutomationRuleFormDto { ProjectId = projectId });
            if (vm == null) return Denied();
            return View("Form", vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(Prefix = "Form")] AutomationRuleFormDto form)
        {
            var result = await _rules.CreateAsync(UserId, form);
            if (result.Succeeded)
            {
                TempData["Success"] = "Rule created.";
                return RedirectToAction(nameof(Index), new { projectId = form.ProjectId });
            }

            AddError(result, "Form");
            var vm = await BuildFormAsync(form.ProjectId, null, form);
            if (vm == null) return Denied();
            return View("Form", vm);
        }

        // ---------------------------------------------------------------- edit

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var rule = await _rules.GetAsync(UserId, id);
            if (rule == null) return Denied();

            var form = new AutomationRuleFormDto
            {
                ProjectId = rule.ProjectId,
                Name = rule.Name,
                TriggerType = rule.TriggerType,
                ActionType = rule.ActionType,
                DueDateLeadMinutes = rule.DueDateLeadMinutes,
                IsEnabled = rule.IsEnabled,
                WebhookId = rule.WebhookId,
                AutoAssignUserId = rule.AutoAssignUserId,
                LabelIds = rule.LabelIds,
                ColumnIds = rule.ColumnIds
            };

            var vm = await BuildFormAsync(rule.ProjectId, id, form);
            if (vm == null) return Denied();
            return View("Form", vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind(Prefix = "Form")] AutomationRuleFormDto form)
        {
            var result = await _rules.UpdateAsync(UserId, id, form);
            if (result.Succeeded)
            {
                TempData["Success"] = "Rule saved.";
                return RedirectToAction(nameof(Index), new { projectId = form.ProjectId });
            }

            AddError(result, "Form");
            var vm = await BuildFormAsync(form.ProjectId, id, form);
            if (vm == null) return Denied();
            return View("Form", vm);
        }

        // ---------------------------------------------------------------- enable / delete

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Toggle(int id, bool enabled, int projectId)
            => Done(await _rules.SetEnabledAsync(UserId, id, enabled),
                    enabled ? "Rule enabled." : "Rule paused.", nameof(Index), new { projectId });

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, int projectId)
            => Done(await _rules.DeleteAsync(UserId, id), "Rule deleted.", nameof(Index), new { projectId });

        // ---------------------------------------------------------------- helpers

        private async Task<AutomationFormViewModel?> BuildFormAsync(int projectId, int? ruleId, AutomationRuleFormDto form)
        {
            var scope = await BuildScopeAsync<AutomationIndexViewModel>(Permission, projectId);
            if (scope == null || scope.Projects.All(p => p.Id != projectId)) return null;

            var options = await _rules.GetFormOptionsAsync(UserId, projectId);
            if (options == null) return null;

            return new AutomationFormViewModel
            {
                RuleId = ruleId,
                WorkspaceName = scope.WorkspaceName,
                ProjectName = scope.Projects.First(p => p.Id == projectId).Name,
                Form = form,
                Options = options
            };
        }

        private IActionResult Denied()
        {
            TempData["Error"] = "You can't open this. It may not exist, or you may not have permission.";
            return RedirectToAction(nameof(Index));
        }
    }
}
