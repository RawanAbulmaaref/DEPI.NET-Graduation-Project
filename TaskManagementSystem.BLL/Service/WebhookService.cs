using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.DAL.Seed;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class WebhookService : IWebhookService
{
    private readonly IWebhookRepository _webhooks;
    private readonly IWebhookEventRepository _events;
    private readonly IProjectRepository _projects;
    private readonly IPermissionChecker _permissions;
    private readonly IUnitOfWork _uow;

    public WebhookService(IWebhookRepository webhooks,
                          IWebhookEventRepository events,
                          IProjectRepository projects,
                          IPermissionChecker permissions,
                          IUnitOfWork uow)
    {
        _webhooks = webhooks;
        _events = events;
        _projects = projects;
        _permissions = permissions;
        _uow = uow;
    }

    public async Task<IReadOnlyList<WebhookDto>> GetByProjectAsync(string userId, int projectId)
    {
        if (!await CanManageProjectAsync(userId, projectId))
            return new List<WebhookDto>();

        var items = await _webhooks.GetByProjectAsync(projectId);
        return items.Select(ToDto).ToList();
    }

    public async Task<WebhookDto?> GetAsync(string userId, int webhookId)
    {
        var webhook = await _webhooks.GetWithEventsAsync(webhookId);
        if (webhook == null || !await CanManageProjectAsync(userId, webhook.ProjectId))
            return null;

        return ToDto(webhook);
    }

    public async Task<ServiceResult<int>> CreateAsync(string userId, WebhookFormDto form)
    {
        if (!await CanManageProjectAsync(userId, form.ProjectId))
            return ServiceResult<int>.Fail("You do not have permission to manage webhooks in this project.");

        var error = Validate(form, out var name, out var events);
        if (error != null) return ServiceResult<int>.Fail(error.Error!, error.ErrorField);

        if (await _webhooks.NameExistsInProjectAsync(form.ProjectId, name))
            return ServiceResult<int>.Fail("A webhook with this name already exists in the project.", "Name");

        var webhook = new Webhook
        {
            ProjectId = form.ProjectId,
            Name = name,
            TargetUrl = form.TargetUrl.Trim(),
            IsActive = form.IsActive,
            WebhookEvents = events.Select(e => new WebhookEvent { EventName = e }).ToList()
        };

        await _webhooks.AddAsync(webhook);
        await _uow.SaveChangesAsync();
        return ServiceResult<int>.Ok(webhook.Id);
    }

    public async Task<ServiceResult> UpdateAsync(string userId, int webhookId, WebhookFormDto form)
    {
        var webhook = await _webhooks.GetWithEventsAsync(webhookId);
        if (webhook == null || !await CanManageProjectAsync(userId, webhook.ProjectId))
            return ServiceResult.Fail("Webhook not found.");

        var error = Validate(form, out var name, out var events);
        if (error != null) return error;

        if (await _webhooks.NameExistsInProjectAsync(webhook.ProjectId, name, webhookId))
            return ServiceResult.Fail("A webhook with this name already exists in the project.", "Name");

        webhook.Name = name;
        webhook.TargetUrl = form.TargetUrl.Trim();
        webhook.IsActive = form.IsActive;

        // Only touch the events that changed
        var toRemove = webhook.WebhookEvents.Where(e => !events.Contains(e.EventName)).ToList();
        foreach (var e in toRemove) _events.Remove(e);

        var existing = webhook.WebhookEvents.Select(e => e.EventName).ToHashSet();
        foreach (var eventName in events.Where(e => !existing.Contains(e)))
            webhook.WebhookEvents.Add(new WebhookEvent { WebhookId = webhookId, EventName = eventName });

        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> SetActiveAsync(string userId, int webhookId, bool isActive)
    {
        var webhook = await _webhooks.GetByIdAsync(webhookId);
        if (webhook == null || !await CanManageProjectAsync(userId, webhook.ProjectId))
            return ServiceResult.Fail("Webhook not found.");

        webhook.IsActive = isActive;
        _webhooks.Update(webhook);
        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(string userId, int webhookId)
    {
        var webhook = await _webhooks.GetByIdAsync(webhookId);
        if (webhook == null || !await CanManageProjectAsync(userId, webhook.ProjectId))
            return ServiceResult.Fail("Webhook not found.");

        // Rules that call this webhook keep working: their WebhookId is set to null
        // (events are deleted by the cascade).
        _webhooks.Remove(webhook);
        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    // ---------- helpers ----------

    private static ServiceResult? Validate(WebhookFormDto form, out string name, out List<string> events)
    {
        name = (form.Name ?? string.Empty).Trim();
        events = (form.Events ?? new List<string>()).Distinct().ToList();

        if (name.Length == 0) return ServiceResult.Fail("Webhook name is required.", "Name");
        if (name.Length > 100) return ServiceResult.Fail("Name can be up to 100 characters.", "Name");

        var url = (form.TargetUrl ?? string.Empty).Trim();
        if (url.Length == 0) return ServiceResult.Fail("Target URL is required.", "TargetUrl");
        if (url.Length > 500) return ServiceResult.Fail("URL can be up to 500 characters.", "TargetUrl");
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            return ServiceResult.Fail("Target URL must be a valid http or https address.", "TargetUrl");

        if (events.Count == 0) return ServiceResult.Fail("Choose at least one event.", "Events");
        if (events.Any(e => !WebhookEventNames.All.Contains(e)))
            return ServiceResult.Fail("One of the selected events is not supported.", "Events");

        return null;
    }

    private static WebhookDto ToDto(Webhook w) => new()
    {
        Id = w.Id,
        ProjectId = w.ProjectId,
        Name = w.Name,
        TargetUrl = w.TargetUrl,
        IsActive = w.IsActive,
        Events = w.WebhookEvents.Select(e => e.EventName).OrderBy(e => e).ToList()
    };

    private async Task<bool> CanManageProjectAsync(string userId, int projectId)
    {
        var project = await _projects.GetByIdAsync(projectId);
        if (project == null) return false;
        return await _permissions.HasPermissionAsync(userId, PermissionNames.AutomationManage,
                                                     workspaceId: project.WorkspaceId);
    }
}
