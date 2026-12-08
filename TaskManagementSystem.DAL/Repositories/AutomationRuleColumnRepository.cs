using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class AutomationRuleColumnRepository : GenericRepository<AutomationRuleColumn>, IAutomationRuleColumnRepository
{
    public AutomationRuleColumnRepository(AppDbContext context) : base(context) { }

    public async Task RemoveAllByRuleAsync(int ruleId)
    {
        var rows = await _set.Where(c => c.RuleId == ruleId).ToListAsync();
        _set.RemoveRange(rows);
    }
}
