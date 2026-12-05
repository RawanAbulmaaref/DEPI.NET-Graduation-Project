using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface IWebhookRepository : IGenericRepository<Webhook>
{
    // Webhooks of a project with their events loaded
    Task<IReadOnlyList<Webhook>> GetByProjectAsync(int projectId);

    // One webhook with its events (tracked, so it can be edited)
    Task<Webhook?> GetWithEventsAsync(int webhookId);

    // Active webhooks of the project subscribed to the given event (used when dispatching)
    Task<IReadOnlyList<Webhook>> GetActiveByEventAsync(int projectId, string eventName);

    Task<bool> NameExistsInProjectAsync(int projectId, string name, int? excludeWebhookId = null);
}
