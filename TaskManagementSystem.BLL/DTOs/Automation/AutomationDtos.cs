using TaskManagementSystem.BLL.Common;
using TaskManagementSystem.BLL.DTOs.Lookup;

namespace TaskManagementSystem.BLL.DTOs.Automation;

public record AutomationRuleDto(
    int Id,
    int ProjectId,
    string ProjectName,
    string Name,
    string TriggerType,
    string ActionType,
    int? DueDateLeadMinutes,
    string? AutoAssignUserId,
    string? AutoAssignUserName,
    int? WebhookId,
    string? WebhookName,
    bool IsEnabled,
    DateTime CreatedAt,
    IReadOnlyList<Lookup.LabelOptionDto> Labels,
    IReadOnlyList<Lookup.ColumnOptionDto> Columns)
{
    public string TriggerLabel => AutomationTriggerTypes.LabelFor(TriggerType);

    public string ActionLabel => AutomationActionTypes.LabelFor(ActionType);

    public string Summary => $"{TriggerLabel} -> {ActionLabel}";

    public string Icon => TriggerType switch
    {
        AutomationTriggerTypes.TaskCreated => "plus-circle",
        AutomationTriggerTypes.TaskStatusChanged => "check2-square",
        AutomationTriggerTypes.TaskDueDateApproaching => "bell",
        AutomationTriggerTypes.AllSubtasksCompleted => "list-check",
        AutomationTriggerTypes.PriorityChanged => "lightning",
        _ => "gear",
    };

    public string ConditionsText
    {
        get
        {
            var parts = new List<string>();
            if (Columns.Count > 0)
                parts.Add($"in {string.Join(", ", Columns.Select(c => c.Name))}");
            if (Labels.Count > 0)
                parts.Add($"with labels {string.Join(", ", Labels.Select(l => l.Name))}");
            if (DueDateLeadMinutes.HasValue)
                parts.Add($"{DueDateLeadMinutes} min before the due date");

            return parts.Count == 0 ? "No extra conditions" : string.Join(" · ", parts);
        }
    }

    public string ActionDetail => ActionType switch
    {
        AutomationActionTypes.AutoAssign => AutoAssignUserName ?? "Choose a user",
        AutomationActionTypes.MoveToColumn => Columns.Count == 0 ? "Choose a column" : string.Join(", ", Columns.Select(c => c.Name)),
        AutomationActionTypes.AddLabels => Labels.Count == 0 ? "Choose labels" : string.Join(", ", Labels.Select(l => l.Name)),
        AutomationActionTypes.CallWebhook => WebhookName ?? "Choose a webhook",
        _ => "In-app notification",
    };
}

public record AutomationRuleInputDto(
    int ProjectId,
    string Name,
    string TriggerType,
    string ActionType,
    int? DueDateLeadMinutes,
    string? AutoAssignUserId,
    int? WebhookId,
    bool IsEnabled,
    IReadOnlyList<int> LabelIds,
    IReadOnlyList<int> ColumnIds);

// What one run of the engine did
public record AutomationRunResultDto(
    DateTime StartedAt,
    DateTime FinishedAt,
    int RulesEvaluated,
    int TasksMatched,
    int ActionsExecuted,
    IReadOnlyList<string> Messages)
{
    public bool HasActions => ActionsExecuted > 0;

    public string Summary => $"{RulesEvaluated} rule(s) checked, {TasksMatched} task(s) matched, {ActionsExecuted} action(s) applied";
}
