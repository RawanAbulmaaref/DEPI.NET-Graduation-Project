using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.Common;
using TaskManagementSystem.BLL.DTOs.Webhooks;
using TaskManagementSystem.BLL.Service.Interfaces;
using TaskMangementSystem.PL.Models;
using TaskMangementSystem.PL.Services;

namespace TaskMangementSystem.PL.Controllers;

// Webhooks: the endpoint list, the form, pause/resume, delete and a test delivery
public class WebhooksController : Controller
{
    private readonly IWebhookService _webhookService;
    private readonly ILookupService _lookupService;

    public WebhooksController(IWebhookService webhookService, ILookupService lookupService)
    {
        _webhookService = webhookService;
        _lookupService = lookupService;
    }

    public async Task<IActionResult> Index(int? projectId, CancellationToken cancellationToken)
    {
        var resolvedProjectId = projectId ?? await _lookupService.GetDefaultProjectIdAsync(cancellationToken);
        var webhooks = resolvedProjectId.HasValue
            ? await _webhookService.GetByProjectAsync(resolvedProjectId.Value, cancellationToken)
            : Array.Empty<WebhookDto>();

        await FillChromeAsync(resolvedProjectId, "Webhooks", cancellationToken);
        ViewData["EventNames"] = WebhookEventNames.All;

        return View(webhooks);
    }

    public async Task<IActionResult> Create(int? projectId, CancellationToken cancellationToken)
    {
        var resolvedProjectId = projectId ?? await _lookupService.GetDefaultProjectIdAsync(cancellationToken);
        await FillChromeAsync(resolvedProjectId, "New webhook", cancellationToken);
        ViewData["EventNames"] = WebhookEventNames.All;

        return View(new WebhookFormModel
        {
            ProjectId = resolvedProjectId ?? 0,
            IsActive = true,
            Events = new List<string> { WebhookEventNames.TaskCreated, WebhookEventNames.TaskCompleted },
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(WebhookFormModel form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await FillChromeAsync(form.ProjectId, "New webhook", cancellationToken);
            ViewData["EventNames"] = WebhookEventNames.All;
            return View(form);
        }

        var result = await _webhookService.CreateAsync(ToInput(form), cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            await FillChromeAsync(form.ProjectId, "New webhook", cancellationToken);
            ViewData["EventNames"] = WebhookEventNames.All;
            return View(form);
        }

        TempData["Success"] = $"Webhook '{result.Value?.Name}' was created.";
        return RedirectToAction(nameof(Index), new { projectId = form.ProjectId });
    }

    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var webhook = await _webhookService.GetAsync(id, cancellationToken);
        if (webhook == null)
        {
            TempData["Error"] = "That webhook no longer exists.";
            return RedirectToAction(nameof(Index));
        }

        await FillChromeAsync(webhook.ProjectId, "Edit webhook", cancellationToken);
        ViewData["EventNames"] = WebhookEventNames.All;

        return View(new WebhookFormModel
        {
            Id = webhook.Id,
            ProjectId = webhook.ProjectId,
            Name = webhook.Name,
            TargetUrl = webhook.TargetUrl,
            IsActive = webhook.IsActive,
            Events = webhook.Events.ToList(),
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(WebhookFormModel form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await FillChromeAsync(form.ProjectId, "Edit webhook", cancellationToken);
            ViewData["EventNames"] = WebhookEventNames.All;
            return View(form);
        }

        var result = await _webhookService.UpdateAsync(form.Id, ToInput(form), cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            await FillChromeAsync(form.ProjectId, "Edit webhook", cancellationToken);
            ViewData["EventNames"] = WebhookEventNames.All;
            return View(form);
        }

        TempData["Success"] = $"Webhook '{result.Value?.Name}' was updated.";
        return RedirectToAction(nameof(Index), new { projectId = form.ProjectId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id, bool isActive, int? projectId, CancellationToken cancellationToken)
    {
        var result = await _webhookService.SetActiveAsync(id, isActive, cancellationToken);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? (isActive ? "The webhook is active again." : "The webhook is paused.")
            : result.Error;

        return RedirectToAction(nameof(Index), new { projectId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int? projectId, CancellationToken cancellationToken)
    {
        var result = await _webhookService.DeleteAsync(id, cancellationToken);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? "The webhook was deleted."
            : result.Error;

        return RedirectToAction(nameof(Index), new { projectId });
    }

    // Sends one sample POST to the endpoint so the team can see it answering
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Test(int id, int? projectId, CancellationToken cancellationToken)
    {
        var result = await _webhookService.SendTestAsync(id, null, cancellationToken);

        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
        }
        else
        {
            TempData[result.Value!.Succeeded ? "Success" : "Error"] =
                $"Test delivery to webhook {id}: {result.Value.StatusText}";
        }

        return RedirectToAction(nameof(Index), new { projectId });
    }

    private static WebhookInputDto ToInput(WebhookFormModel form)
        => new(form.ProjectId, form.Name, form.TargetUrl, form.IsActive, form.Events ?? new List<string>());

    private async Task FillChromeAsync(int? projectId, string title, CancellationToken cancellationToken)
    {
        ViewData["ActiveNav"] = "webhooks";
        ViewData["Section"] = "Automation";
        ViewData["Title"] = title;
        ViewData["ProjectId"] = projectId;
        ViewData["Projects"] = await _lookupService.GetProjectsAsync(cancellationToken);
    }
}
