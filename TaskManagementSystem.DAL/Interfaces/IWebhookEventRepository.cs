using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface IWebhookEventRepository : IGenericRepository<WebhookEvent>
{
    // Drops every event row of a webhook, used when the subscription list is replaced
    Task RemoveAllByWebhookAsync(int webhookId);
}
