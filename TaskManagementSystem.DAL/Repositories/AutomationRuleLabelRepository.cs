using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class AutomationRuleLabelRepository : GenericRepository<AutomationRuleLabel>, IAutomationRuleLabelRepository
{
    public AutomationRuleLabelRepository(AppDbContext context) : base(context) { }

    public async Task RemoveAllByRuleAsync(int ruleId)
    {
        var rows = await _set.Where(l => l.RuleId == ruleId).ToListAsync();
        _set.RemoveRange(rows);
    }
}
