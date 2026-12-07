using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface IAutomationRuleRepository : IGenericRepository<AutomationRule>
{
    // Rules of a project with their labels, columns, webhook and assignee loaded
    Task<IReadOnlyList<AutomationRule>> GetByProjectAsync(int projectId);

    // One rule with everything the mapper reads
    Task<AutomationRule?> GetDetailsAsync(int ruleId);

    // Enabled rules of every project that listen to this trigger, used by the background job
    Task<IReadOnlyList<AutomationRule>> GetEnabledByTriggerAsync(string triggerType);

    // Enabled rules of one project for a trigger, used when a task changes
    Task<IReadOnlyList<AutomationRule>> GetEnabledByProjectAndTriggerAsync(int projectId, string triggerType);

    Task<bool> NameExistsInProjectAsync(int projectId, string name, int? excludeRuleId = null);
}
