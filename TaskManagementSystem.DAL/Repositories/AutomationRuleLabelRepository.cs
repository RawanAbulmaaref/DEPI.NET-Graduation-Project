using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class AutomationRuleLabelRepository : GenericRepository<AutomationRuleLabel>, IAutomationRuleLabelRepository
{
    public AutomationRuleLabelRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<AutomationRuleLabel>> GetByRuleAsync(int ruleId)
        => await _set.AsNoTracking().Where(x => x.RuleId == ruleId).ToListAsync();

    public async Task RemoveAllForRuleAsync(int ruleId)
    {
        var items = await _set.Where(x => x.RuleId == ruleId).ToListAsync();
        _set.RemoveRange(items);
    }
}
