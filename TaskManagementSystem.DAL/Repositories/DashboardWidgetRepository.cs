using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class DashboardWidgetRepository : GenericRepository<DashboardWidget>, IDashboardWidgetRepository
{
    public DashboardWidgetRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<DashboardWidget>> GetByUserAsync(string userId)
        => await _set.Where(w => w.UserId == userId)
            .OrderBy(w => w.DisplayPosition)
            .ToListAsync();

    public async Task<bool> HasAnyAsync(string userId)
        => await _set.AnyAsync(w => w.UserId == userId);
}
