using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface IAutomationRuleRepository : IGenericRepository<AutomationRule>
{
    // Rules of a project with their labels, columns and webhook loaded
    Task<IReadOnlyList<AutomationRule>> GetByProjectAsync(int projectId);

    // One rule with labels + columns (tracked, so it can be edited)
    Task<AutomationRule?> GetWithDetailsAsync(int ruleId);

    // Enabled rules of the project for one trigger (used by the automation engine)
    Task<IReadOnlyList<AutomationRule>> GetEnabledByTriggerAsync(int projectId, string triggerType);

    Task<bool> NameExistsInProjectAsync(int projectId, string name, int? excludeRuleId = null);
}
