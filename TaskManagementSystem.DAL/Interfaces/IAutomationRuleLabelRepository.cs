using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface IAutomationRuleLabelRepository : IGenericRepository<AutomationRuleLabel>
{
    Task RemoveAllByRuleAsync(int ruleId);
}
