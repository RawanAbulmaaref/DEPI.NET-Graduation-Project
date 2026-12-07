using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class WebhookRepository : GenericRepository<Webhook>, IWebhookRepository
{
    public WebhookRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<Webhook>> GetByProjectAsync(int projectId)
        => await _set.AsNoTracking()
            .Include(w => w.WebhookEvents)
            .Where(w => w.ProjectId == projectId)
            .OrderBy(w => w.Name)
            .ToListAsync();

    public async Task<Webhook?> GetDetailsAsync(int webhookId)
        => await _set
            .Include(w => w.WebhookEvents)
            .Include(w => w.Project)
            .FirstOrDefaultAsync(w => w.Id == webhookId);

    public async Task<bool> NameExistsInProjectAsync(int projectId, string name, int? excludeWebhookId = null)
        => await _set.AnyAsync(w => w.ProjectId == projectId
                                     && (excludeWebhookId == null || w.Id != excludeWebhookId)
                                     && w.Name == name);
}
