using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Interfaces;

// Needs the Automation.Manage permission in the project's workspace.
public interface IAutomationRuleService
{
    Task<IReadOnlyList<AutomationRuleDto>> GetByProjectAsync(string userId, int projectId);
    Task<AutomationRuleDto?> GetAsync(string userId, int ruleId);

    // Labels, columns, webhooks and people the rule form can choose from (null when not allowed)
    Task<AutomationRuleOptionsDto?> GetFormOptionsAsync(string userId, int projectId);

    Task<ServiceResult<int>> CreateAsync(string userId, AutomationRuleFormDto form);
    Task<ServiceResult> UpdateAsync(string userId, int ruleId, AutomationRuleFormDto form);
    Task<ServiceResult> SetEnabledAsync(string userId, int ruleId, bool isEnabled);
    Task<ServiceResult> DeleteAsync(string userId, int ruleId);
}
