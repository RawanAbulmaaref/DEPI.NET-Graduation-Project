using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class AutomationRuleRepository : GenericRepository<AutomationRule>, IAutomationRuleRepository
{
    public AutomationRuleRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<AutomationRule>> GetByProjectAsync(int projectId)
        => await WithDetails(true)
            .Where(r => r.ProjectId == projectId)
            .OrderBy(r => r.Name)
            .ToListAsync();

    public async Task<AutomationRule?> GetDetailsAsync(int ruleId)
        => await WithDetails(false)
            .FirstOrDefaultAsync(r => r.Id == ruleId);

    public async Task<IReadOnlyList<AutomationRule>> GetEnabledByTriggerAsync(string triggerType)
        => await WithDetails(true)
            .Where(r => r.IsEnabled && r.TriggerType == triggerType)
            .ToListAsync();

    public async Task<IReadOnlyList<AutomationRule>> GetEnabledByProjectAndTriggerAsync(int projectId, string triggerType)
        => await WithDetails(true)
            .Where(r => r.IsEnabled && r.ProjectId == projectId && r.TriggerType == triggerType)
            .ToListAsync();

    public async Task<bool> NameExistsInProjectAsync(int projectId, string name, int? excludeRuleId = null)
        => await _set.AnyAsync(r => r.ProjectId == projectId
                                     && (excludeRuleId == null || r.Id != excludeRuleId)
                                     && r.Name == name);

    private IQueryable<AutomationRule> WithDetails(bool asNoTracking)
    {
        var query = asNoTracking ? _set.AsNoTracking() : _set.AsQueryable();

        return query
            .Include(r => r.Webhook)
            .Include(r => r.AutoAssignUser)
            .Include(r => r.AutomationRuleLabels).ThenInclude(l => l.Label)
            .Include(r => r.AutomationRuleColumns).ThenInclude(c => c.BoardColumn);
    }
}
