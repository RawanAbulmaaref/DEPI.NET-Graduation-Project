using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface IWebhookRepository : IGenericRepository<Webhook>
{
    Task<IReadOnlyList<Webhook>> GetByProjectAsync(int projectId);

    // The webhook with its subscribed events loaded
    Task<Webhook?> GetDetailsAsync(int webhookId);

    Task<bool> NameExistsInProjectAsync(int projectId, string name, int? excludeWebhookId = null);
}
