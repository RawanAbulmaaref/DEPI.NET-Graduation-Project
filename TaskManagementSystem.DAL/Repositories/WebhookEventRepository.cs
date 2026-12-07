using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class WebhookEventRepository : GenericRepository<WebhookEvent>, IWebhookEventRepository
{
    public WebhookEventRepository(AppDbContext context) : base(context) { }

    public async Task RemoveAllByWebhookAsync(int webhookId)
    {
        var rows = await _set.Where(e => e.WebhookId == webhookId).ToListAsync();
        _set.RemoveRange(rows);
    }
}
