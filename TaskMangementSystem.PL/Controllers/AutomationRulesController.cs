using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.Common;
using TaskManagementSystem.BLL.DTOs.Automation;
using TaskManagementSystem.BLL.Service.Interfaces;
using TaskMangementSystem.PL.Models;
using TaskMangementSystem.PL.Services;

namespace TaskMangementSystem.PL.Controllers;

// Automation rules: the rule list, the builder, enable/disable, test and run now
public class AutomationRulesController : Controller
{
    private readonly IAutomationRuleService _ruleService;
    private readonly IAutomationEngineService _engineService;
    private readonly ILookupService _lookupService;

    public AutomationRulesController(
        IAutomationRuleService ruleService,
        IAutomationEngineService engineService,
        ILookupService lookupService)
    {
        _ruleService = ruleService;
        _engineService = engineService;
        _lookupService = lookupService;
    }

    public async Task<IActionResult> Index(int? projectId, CancellationToken cancellationToken)
    {
        var resolvedProjectId = projectId ?? await _lookupService.GetDefaultProjectIdAsync(cancellationToken);
        var rules = resolvedProjectId.HasValue
            ? await _ruleService.GetByProjectAsync(resolvedProjectId.Value, cancellationToken)
            : Array.Empty<AutomationRuleDto>();

        await FillChromeAsync(resolvedProjectId, cancellationToken);
        await FillOptionsAsync(resolvedProjectId, cancellationToken);

        return View(rules);
    }

    public async Task<IActionResult> Create(int? projectId, CancellationToken cancellationToken)
    {
        var resolvedProjectId = projectId ?? await _lookupService.GetDefaultProjectIdAsync(cancellationToken);
        await FillChromeAsync(resolvedProjectId, cancellationToken);
        await FillOptionsAsync(resolvedProjectId, cancellationToken);
        ViewData["Title"] = "New automation rule";

        return View(new AutomationRuleFormModel
        {
            ProjectId = resolvedProjectId ?? 0,
            TriggerType = AutomationTriggerTypes.TaskStatusChanged,
            ActionType = AutomationActionTypes.Notify,
            DueDateLeadMinutes = 1440,
            IsEnabled = true,
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AutomationRuleFormModel form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await FillChromeAsync(form.ProjectId, cancellationToken);
            await FillOptionsAsync(form.ProjectId, cancellationToken);
            ViewData["Title"] = "New automation rule";
            return View(form);
        }

        var result = await _ruleService.CreateAsync(ToInput(form), cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            await FillChromeAsync(form.ProjectId, cancellationToken);
            await FillOptionsAsync(form.ProjectId, cancellationToken);
            ViewData["Title"] = "New automation rule";
            return View(form);
        }

        TempData["Success"] = $"Rule '{result.Value?.Name}' was created.";
        return RedirectToAction(nameof(Index), new { projectId = form.ProjectId });
    }

    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var rule = await _ruleService.GetAsync(id, cancellationToken);
        if (rule == null)
        {
            TempData["Error"] = "That rule no longer exists.";
            return RedirectToAction(nameof(Index));
        }

        await FillChromeAsync(rule.ProjectId, cancellationToken);
        await FillOptionsAsync(rule.ProjectId, cancellationToken);
        ViewData["Title"] = "Edit automation rule";

        return View(new AutomationRuleFormModel
        {
            Id = rule.Id,
            ProjectId = rule.ProjectId,
            Name = rule.Name,
            TriggerType = rule.TriggerType,
            ActionType = rule.ActionType,
            DueDateLeadMinutes = rule.DueDateLeadMinutes,
            AutoAssignUserId = rule.AutoAssignUserId,
            WebhookId = rule.WebhookId,
            IsEnabled = rule.IsEnabled,
            LabelIds = rule.Labels.Select(l => l.Id).ToList(),
            ColumnIds = rule.Columns.Select(c => c.Id).ToList(),
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(AutomationRuleFormModel form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await FillChromeAsync(form.ProjectId, cancellationToken);
            await FillOptionsAsync(form.ProjectId, cancellationToken);
            ViewData["Title"] = "Edit automation rule";
            return View(form);
        }

        var result = await _ruleService.UpdateAsync(form.Id, ToInput(form), cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            await FillChromeAsync(form.ProjectId, cancellationToken);
            await FillOptionsAsync(form.ProjectId, cancellationToken);
            ViewData["Title"] = "Edit automation rule";
            return View(form);
        }

        TempData["Success"] = $"Rule '{result.Value?.Name}' was updated.";
        return RedirectToAction(nameof(Index), new { projectId = form.ProjectId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id, bool isEnabled, int? projectId, CancellationToken cancellationToken)
    {
        var result = await _ruleService.SetEnabledAsync(id, isEnabled, cancellationToken);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? (isEnabled ? "The rule is now enabled." : "The rule is paused.")
            : result.Error;

        return RedirectToAction(nameof(Index), new { projectId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int? projectId, CancellationToken cancellationToken)
    {
        var result = await _ruleService.DeleteAsync(id, cancellationToken);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? "The rule was deleted."
            : result.Error;

        return RedirectToAction(nameof(Index), new { projectId });
    }

    // "Test rule": reports how many tasks the rule matches right now, without changing anything
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Test(int id, int? projectId, CancellationToken cancellationToken)
    {
        var count = await _engineService.CountMatchingTasksAsync(id, cancellationToken);
        TempData["Success"] = count == 0
            ? "This rule matches no open tasks right now."
            : $"This rule matches {count} open task(s) right now. Nothing was changed.";

        return RedirectToAction(nameof(Index), new { projectId });
    }

    // "Run now": executes the rule once, outside the background job
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Run(int id, int? projectId, CancellationToken cancellationToken)
    {
        var result = await _engineService.RunRuleAsync(id, cancellationToken);
        TempData[result.HasActions ? "Success" : "Error"] = result.Summary;

        return RedirectToAction(nameof(Index), new { projectId });
    }

    private static AutomationRuleInputDto ToInput(AutomationRuleFormModel form)
        => new(
            form.ProjectId,
            form.Name,
            form.TriggerType,
            form.ActionType,
            form.TriggerType == AutomationTriggerTypes.TaskDueDateApproaching ? form.DueDateLeadMinutes : null,
            form.ActionType == AutomationActionTypes.AutoAssign ? form.AutoAssignUserId : null,
            form.ActionType == AutomationActionTypes.CallWebhook ? form.WebhookId : null,
            form.IsEnabled,
            form.LabelIds ?? new List<int>(),
            form.ColumnIds ?? new List<int>());

    private async Task FillChromeAsync(int? projectId, CancellationToken cancellationToken)
    {
        ViewData["ActiveNav"] = "automation";
        ViewData["Section"] = "Automation";
        ViewData["Title"] = ViewData["Title"] as string ?? "Automation rules";
        ViewData["ProjectId"] = projectId;
        ViewData["Projects"] = await _lookupService.GetProjectsAsync(cancellationToken);
    }

    private async Task FillOptionsAsync(int? projectId, CancellationToken cancellationToken)
    {
        ViewData["TriggerTypes"] = AutomationTriggerTypes.All;
        ViewData["ActionTypes"] = AutomationActionTypes.All;
        ViewData["Users"] = await _lookupService.GetUsersAsync(cancellationToken);

        if (!projectId.HasValue)
        {
            ViewData["Labels"] = Array.Empty<TaskManagementSystem.BLL.DTOs.Lookup.LabelOptionDto>();
            ViewData["Columns"] = Array.Empty<TaskManagementSystem.BLL.DTOs.Lookup.ColumnOptionDto>();
            ViewData["Webhooks"] = Array.Empty<TaskManagementSystem.BLL.DTOs.Lookup.WebhookOptionDto>();
            return;
        }

        ViewData["Labels"] = await _lookupService.GetLabelsAsync(projectId.Value, cancellationToken);
        ViewData["Columns"] = await _lookupService.GetColumnsAsync(projectId.Value, cancellationToken);
        ViewData["Webhooks"] = await _lookupService.GetWebhooksAsync(projectId.Value, cancellationToken);
    }
}
