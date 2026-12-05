using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

// Composite key: (RuleId, LabelId)
public interface IAutomationRuleLabelRepository : IGenericRepository<AutomationRuleLabel>
{
    Task<IReadOnlyList<AutomationRuleLabel>> GetByRuleAsync(int ruleId);
    Task RemoveAllForRuleAsync(int ruleId);
}
