using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class AutomationRuleRepository : GenericRepository<AutomationRule>, IAutomationRuleRepository
{
    public AutomationRuleRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<AutomationRule>> GetByProjectAsync(int projectId)
        => await _set.AsNoTracking()
            .Include(r => r.AutomationRuleLabels)
            .Include(r => r.AutomationRuleColumns)
            .Include(r => r.Webhook)
            .Where(r => r.ProjectId == projectId)
            .OrderBy(r => r.Name)
            .ToListAsync();

    public async Task<AutomationRule?> GetWithDetailsAsync(int ruleId)
        => await _set
            .Include(r => r.AutomationRuleLabels)
            .Include(r => r.AutomationRuleColumns)
            .FirstOrDefaultAsync(r => r.Id == ruleId);

    public async Task<IReadOnlyList<AutomationRule>> GetEnabledByTriggerAsync(int projectId, string triggerType)
        => await _set.AsNoTracking()
            .Include(r => r.AutomationRuleLabels)
            .Include(r => r.AutomationRuleColumns)
            .Include(r => r.Webhook)
            .Where(r => r.ProjectId == projectId && r.IsEnabled && r.TriggerType == triggerType)
            .ToListAsync();

    public async Task<bool> NameExistsInProjectAsync(int projectId, string name, int? excludeRuleId = null)
        => await _set.AnyAsync(r => r.ProjectId == projectId
                                    && r.Name == name
                                    && (excludeRuleId == null || r.Id != excludeRuleId));
}
