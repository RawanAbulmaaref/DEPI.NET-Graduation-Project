using TaskManagementSystem.BLL.DTOs.Webhooks;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Interfaces;

public interface IWebhookDispatchService
{
    Task<WebhookDeliveryResultDto> SendAsync(Webhook webhook, string eventName, object payload, CancellationToken cancellationToken = default);
}
