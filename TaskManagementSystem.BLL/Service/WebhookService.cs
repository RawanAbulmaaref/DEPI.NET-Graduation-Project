using TaskManagementSystem.BLL.Common;
using TaskManagementSystem.BLL.DTOs.Webhooks;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;
using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Service;

public class WebhookService : IWebhookService
{
    private const int MaxNameLength = 200;
    private const int MaxUrlLength = 500;
    private const int MaxEvents = 20;

    private readonly IUnitOfWork _unitOfWork;
    private readonly IWebhookRepository _webhookRepository;
    private readonly IWebhookEventRepository _webhookEventRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly IWebhookDispatchService _dispatchService;

    public WebhookService(
        IUnitOfWork unitOfWork,
        IWebhookRepository webhookRepository,
        IWebhookEventRepository webhookEventRepository,
        IProjectRepository projectRepository,
        IWebhookDispatchService dispatchService)
    {
        _unitOfWork = unitOfWork;
        _webhookRepository = webhookRepository;
        _webhookEventRepository = webhookEventRepository;
        _projectRepository = projectRepository;
        _dispatchService = dispatchService;
    }

    public async Task<IReadOnlyList<WebhookDto>> GetByProjectAsync(int projectId, CancellationToken cancellationToken = default)
    {
        var webhooks = await _webhookRepository.GetByProjectAsync(projectId);
        var projectName = (await _projectRepository.GetByIdAsync(projectId))?.Name ?? string.Empty;

        return webhooks
            .Select(w => Map(w, projectName))
            .ToList();
    }

    public async Task<WebhookDto?> GetAsync(int webhookId, CancellationToken cancellationToken = default)
    {
        var webhook = await _webhookRepository.GetDetailsAsync(webhookId);
        if (webhook == null)
            return null;

        var projectName = (await _projectRepository.GetByIdAsync(webhook.ProjectId))?.Name ?? string.Empty;
        return Map(webhook, projectName);
    }

    public async Task<ServiceResult<WebhookDto>> CreateAsync(WebhookInputDto input, CancellationToken cancellationToken = default)
    {
        var validation = await ValidateAsync(input, null, cancellationToken);
        if (!validation.Succeeded)
            return ServiceResult<WebhookDto>.Failure(validation.Error!);

        var webhook = new Webhook
        {
            ProjectId = input.ProjectId,
            Name = input.Name.Trim(),
            TargetUrl = input.TargetUrl.Trim(),
            IsActive = input.IsActive,
        };

        await _webhookRepository.AddAsync(webhook);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await ReplaceEventsAsync(webhook.Id, input.Events, cancellationToken);

        var dto = await GetAsync(webhook.Id, cancellationToken);
        return dto == null
            ? ServiceResult<WebhookDto>.Failure("The webhook was saved but could not be read back.")
            : ServiceResult<WebhookDto>.Success(dto);
    }

    public async Task<ServiceResult<WebhookDto>> UpdateAsync(int webhookId, WebhookInputDto input, CancellationToken cancellationToken = default)
    {
        var webhook = await _webhookRepository.GetByIdAsync(webhookId);
        if (webhook == null)
            return ServiceResult<WebhookDto>.Failure("That webhook no longer exists.");

        var validation = await ValidateAsync(input, webhookId, cancellationToken);
        if (!validation.Succeeded)
            return ServiceResult<WebhookDto>.Failure(validation.Error!);

        webhook.Name = input.Name.Trim();
        webhook.TargetUrl = input.TargetUrl.Trim();
        webhook.IsActive = input.IsActive;

        _webhookRepository.Update(webhook);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await ReplaceEventsAsync(webhookId, input.Events, cancellationToken);

        var dto = await GetAsync(webhookId, cancellationToken);
        return dto == null
            ? ServiceResult<WebhookDto>.Failure("The webhook was saved but could not be read back.")
            : ServiceResult<WebhookDto>.Success(dto);
    }

    public async Task<ServiceResult> SetActiveAsync(int webhookId, bool isActive, CancellationToken cancellationToken = default)
    {
        var webhook = await _webhookRepository.GetByIdAsync(webhookId);
        if (webhook == null)
            return ServiceResult.Failure("That webhook no longer exists.");

        webhook.IsActive = isActive;
        _webhookRepository.Update(webhook);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int webhookId, CancellationToken cancellationToken = default)
    {
        var webhook = await _webhookRepository.GetByIdAsync(webhookId);
        if (webhook == null)
            return ServiceResult.Failure("That webhook no longer exists.");

        await _webhookEventRepository.RemoveAllByWebhookAsync(webhookId);
        _webhookRepository.Remove(webhook);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult<WebhookDeliveryResultDto>> SendTestAsync(int webhookId, string? eventName = null, CancellationToken cancellationToken = default)
    {
        var webhook = await _webhookRepository.GetDetailsAsync(webhookId);
        if (webhook == null)
            return ServiceResult<WebhookDeliveryResultDto>.Failure("That webhook no longer exists.");

        var name = string.IsNullOrWhiteSpace(eventName)
            ? webhook.WebhookEvents.Select(e => e.EventName).FirstOrDefault() ?? WebhookEventNames.TaskUpdated
            : eventName;

        var result = await _dispatchService.SendAsync(webhook, name, new
        {
            message = "This is a test delivery from TaskFlow.",
            webhook = webhook.Name,
        }, cancellationToken);

        return ServiceResult<WebhookDeliveryResultDto>.Success(result);
    }

    private async Task ReplaceEventsAsync(int webhookId, IReadOnlyList<string> events, CancellationToken cancellationToken)
    {
        await _webhookEventRepository.RemoveAllByWebhookAsync(webhookId);

        foreach (var eventName in events.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            await _webhookEventRepository.AddAsync(new WebhookEvent
            {
                WebhookId = webhookId,
                EventName = eventName,
            });
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<ServiceResult> ValidateAsync(WebhookInputDto input, int? excludeWebhookId, CancellationToken cancellationToken)
    {
        if (input.ProjectId <= 0)
            return ServiceResult.Failure("Choose the project the webhook belongs to.");

        if (await _projectRepository.GetByIdAsync(input.ProjectId) == null)
            return ServiceResult.Failure("That project was not found.");

        if (string.IsNullOrWhiteSpace(input.Name))
            return ServiceResult.Failure("Give the webhook a name.");

        if (input.Name.Trim().Length > MaxNameLength)
            return ServiceResult.Failure($"The webhook name cannot be longer than {MaxNameLength} characters.");

        if (string.IsNullOrWhiteSpace(input.TargetUrl))
            return ServiceResult.Failure("Enter the endpoint URL the webhook should post to.");

        if (input.TargetUrl.Trim().Length > MaxUrlLength)
            return ServiceResult.Failure($"The endpoint URL cannot be longer than {MaxUrlLength} characters.");

        if (!Uri.TryCreate(input.TargetUrl.Trim(), UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            return ServiceResult.Failure("The endpoint URL has to start with http:// or https://.");

        if (input.Events.Count > MaxEvents)
            return ServiceResult.Failure($"A webhook can subscribe to at most {MaxEvents} events.");

        var unknown = input.Events.FirstOrDefault(e => !WebhookEventNames.All.Contains(e, StringComparer.OrdinalIgnoreCase));
        if (unknown != null)
            return ServiceResult.Failure($"'{unknown}' is not one of the supported events.");

        if (await _webhookRepository.NameExistsInProjectAsync(input.ProjectId, input.Name.Trim(), excludeWebhookId))
            return ServiceResult.Failure("A webhook with that name already exists in this project.");

        return ServiceResult.Success();
    }

    private static WebhookDto Map(Webhook webhook, string projectName)
        => new(
            webhook.Id,
            webhook.ProjectId,
            projectName,
            webhook.Name,
            webhook.TargetUrl,
            webhook.IsActive,
            webhook.WebhookEvents.Select(e => e.EventName).OrderBy(n => n, StringComparer.Ordinal).ToList());
}
