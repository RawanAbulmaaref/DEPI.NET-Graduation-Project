using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface IWebhookEventRepository : IGenericRepository<WebhookEvent>
{
    Task<IReadOnlyList<WebhookEvent>> GetByWebhookAsync(int webhookId);

    // Marks every event of the webhook for deletion (call SaveChanges afterwards)
    Task RemoveAllForWebhookAsync(int webhookId);
}
