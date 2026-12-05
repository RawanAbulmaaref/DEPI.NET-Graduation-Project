using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

// Composite key: (RuleId, ColumnId)
public interface IAutomationRuleColumnRepository : IGenericRepository<AutomationRuleColumn>
{
    Task<IReadOnlyList<AutomationRuleColumn>> GetByRuleAsync(int ruleId);
    Task RemoveAllForRuleAsync(int ruleId);
}
