using TaskManagementSystem.BLL.DTOs.Automation;
using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Interfaces;

public interface IAutomationRuleService
{
    Task<IReadOnlyList<AutomationRuleDto>> GetByProjectAsync(int projectId, CancellationToken cancellationToken = default);
    Task<AutomationRuleDto?> GetAsync(int ruleId, CancellationToken cancellationToken = default);
    Task<ServiceResult<AutomationRuleDto>> CreateAsync(AutomationRuleInputDto input, CancellationToken cancellationToken = default);
    Task<ServiceResult<AutomationRuleDto>> UpdateAsync(int ruleId, AutomationRuleInputDto input, CancellationToken cancellationToken = default);
    Task<ServiceResult> SetEnabledAsync(int ruleId, bool isEnabled, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteAsync(int ruleId, CancellationToken cancellationToken = default);
}
