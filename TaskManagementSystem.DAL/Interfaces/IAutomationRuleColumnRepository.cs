using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface IAutomationRuleColumnRepository : IGenericRepository<AutomationRuleColumn>
{
    Task RemoveAllByRuleAsync(int ruleId);
}
