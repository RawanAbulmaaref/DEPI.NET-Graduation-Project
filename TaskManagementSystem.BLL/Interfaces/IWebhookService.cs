using TaskManagementSystem.BLL.DTOs.Webhooks;
using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Interfaces;

public interface IWebhookService
{
    Task<IReadOnlyList<WebhookDto>> GetByProjectAsync(int projectId, CancellationToken cancellationToken = default);
    Task<WebhookDto?> GetAsync(int webhookId, CancellationToken cancellationToken = default);
    Task<ServiceResult<WebhookDto>> CreateAsync(WebhookInputDto input, CancellationToken cancellationToken = default);
    Task<ServiceResult<WebhookDto>> UpdateAsync(int webhookId, WebhookInputDto input, CancellationToken cancellationToken = default);
    Task<ServiceResult> SetActiveAsync(int webhookId, bool isActive, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteAsync(int webhookId, CancellationToken cancellationToken = default);
    Task<ServiceResult<WebhookDeliveryResultDto>> SendTestAsync(int webhookId, string? eventName = null, CancellationToken cancellationToken = default);
}
