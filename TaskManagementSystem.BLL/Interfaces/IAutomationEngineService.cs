using TaskManagementSystem.BLL.DTOs.Automation;

namespace TaskManagementSystem.BLL.Interfaces;

public interface IAutomationEngineService
{
    Task<AutomationRunResultDto> RunDueDateRulesAsync(CancellationToken cancellationToken = default);
    Task<AutomationRunResultDto> ExecuteForTaskAsync(int taskId, string triggerType, CancellationToken cancellationToken = default);
    Task<AutomationRunResultDto> RunRuleAsync(int ruleId, CancellationToken cancellationToken = default);
    Task<int> CountMatchingTasksAsync(int ruleId, CancellationToken cancellationToken = default);
}
