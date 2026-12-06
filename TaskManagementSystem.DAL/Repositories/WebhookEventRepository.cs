using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class WebhookEventRepository : GenericRepository<WebhookEvent>, IWebhookEventRepository
{
    public WebhookEventRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<WebhookEvent>> GetByWebhookAsync(int webhookId)
        => await _set.AsNoTracking()
            .Where(e => e.WebhookId == webhookId)
            .OrderBy(e => e.EventName)
            .ToListAsync();

    public async Task RemoveAllForWebhookAsync(int webhookId)
    {
        var events = await _set.Where(e => e.WebhookId == webhookId).ToListAsync();
        _set.RemoveRange(events);
    }
}
