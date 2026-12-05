using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.BLL.Common;
using TaskManagementSystem.BLL.DTOs.Automation;
using TaskManagementSystem.BLL.Service.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class AutomationEngineService : IAutomationEngineService
{
    // The due date rule runs on a timer, so it would notify the same task on every scan.
    // This remembers what was already handled today. It is process memory on purpose:
    // persisting it would need a delivery table, which is not part of the current schema.
    private static readonly ConcurrentDictionary<string, DateTime> HandledNotifications = new();
    private static DateTime _lastCleanup = DateTime.UtcNow;

    private readonly IUnitOfWork _unitOfWork;
    private readonly IAutomationRuleRepository _ruleRepository;
    private readonly ITaskItemRepository _taskRepository;
    private readonly IWebhookDispatchService _webhookDispatchService;

    public AutomationEngineService(
        IUnitOfWork unitOfWork,
        IAutomationRuleRepository ruleRepository,
        ITaskItemRepository taskRepository,
        IWebhookDispatchService webhookDispatchService)
    {
        _unitOfWork = unitOfWork;
        _ruleRepository = ruleRepository;
        _taskRepository = taskRepository;
        _webhookDispatchService = webhookDispatchService;
    }

    public async Task<AutomationRunResultDto> RunDueDateRulesAsync(CancellationToken cancellationToken = default)
    {
        var startedAt = DateTime.UtcNow;
        var messages = new List<string>();
        var rulesEvaluated = 0;
        var tasksMatched = 0;
        var actionsExecuted = 0;

        CleanupHandledNotifications();

        var rules = await _ruleRepository.GetEnabledByTriggerAsync(AutomationTriggerTypes.TaskDueDateApproaching);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var fromUtc = DateTime.SpecifyKind(today.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);

        foreach (var rule in rules)
        {
            rulesEvaluated++;

            var leadMinutes = rule.DueDateLeadMinutes ?? 1440;
            var horizonDays = Math.Max(1, (int)Math.Ceiling(leadMinutes / 1440d));
            var toUtc = fromUtc.AddDays(horizonDays + 1);

            var tasks = await _taskRepository.Query()
                .Where(t => t.Column.Board.ProjectId == rule.ProjectId
                            && !t.IsArchived
                            && t.CompletedAt == null
                            && t.DueDate != null
                            && t.DueDate >= fromUtc
                            && t.DueDate < toUtc)
                .ToListAsync(cancellationToken);

            foreach (var task in tasks)
            {
                if (!Matches(rule, task))
                    continue;

                tasksMatched++;
                actionsExecuted += await ApplyActionsAsync(rule, task, AutomationTriggerTypes.TaskDueDateApproaching, messages, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
        }

        return new AutomationRunResultDto(startedAt, DateTime.UtcNow, rulesEvaluated, tasksMatched, actionsExecuted, messages);
    }

    public async Task<AutomationRunResultDto> ExecuteForTaskAsync(int taskId, string triggerType, CancellationToken cancellationToken = default)
    {
        var startedAt = DateTime.UtcNow;
        var messages = new List<string>();
        var tasksMatched = 0;
        var actionsExecuted = 0;

        var task = await _taskRepository.GetDetailsAsync(taskId);
        if (task == null)
            return new AutomationRunResultDto(startedAt, DateTime.UtcNow, 0, 0, 0,
                new List<string> { $"Task {taskId} was not found, so no rule ran." });

        var rules = await _ruleRepository.GetEnabledByProjectAndTriggerAsync(task.Column.Board.ProjectId, triggerType);

        foreach (var rule in rules)
        {
            if (!Matches(rule, task))
                continue;

            tasksMatched++;
            actionsExecuted += await ApplyActionsAsync(rule, task, triggerType, messages, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return new AutomationRunResultDto(startedAt, DateTime.UtcNow, rules.Count, tasksMatched, actionsExecuted, messages);
    }

    public async Task<AutomationRunResultDto> RunRuleAsync(int ruleId, CancellationToken cancellationToken = default)
    {
        var startedAt = DateTime.UtcNow;
        var messages = new List<string>();
        var tasksMatched = 0;
        var actionsExecuted = 0;

        var rule = await _ruleRepository.GetDetailsAsync(ruleId);
        if (rule == null)
            return new AutomationRunResultDto(startedAt, DateTime.UtcNow, 0, 0, 0,
                new List<string> { "That rule no longer exists." });

        var tasks = await _taskRepository.Query()
            .Where(t => t.Column.Board.ProjectId == rule.ProjectId && !t.IsArchived && t.CompletedAt == null)
            .OrderBy(t => t.Id)
            .Take(200)
            .ToListAsync(cancellationToken);

        foreach (var task in tasks)
        {
            if (!Matches(rule, task))
                continue;

            tasksMatched++;
            actionsExecuted += await ApplyActionsAsync(rule, task, rule.TriggerType, messages, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        if (tasksMatched == 0)
            messages.Add($"Rule '{rule.Name}' found no matching tasks right now.");

        return new AutomationRunResultDto(startedAt, DateTime.UtcNow, 1, tasksMatched, actionsExecuted, messages);
    }

    public async Task<int> CountMatchingTasksAsync(int ruleId, CancellationToken cancellationToken = default)
    {
        var rule = await _ruleRepository.GetDetailsAsync(ruleId);
        if (rule == null)
            return 0;

        var tasks = await _taskRepository.Query(true)
            .Where(t => t.Column.Board.ProjectId == rule.ProjectId && !t.IsArchived && t.CompletedAt == null)
            .Include(t => t.Labels)
            .ToListAsync(cancellationToken);

        return tasks.Count(t => Matches(rule, t));
    }

    // A rule's columns are the trigger scope, except for the move action where they are the target
    private static bool Matches(AutomationRule rule, TaskItem task)
    {
        if (rule.ActionType != AutomationActionTypes.MoveToColumn
            && rule.AutomationRuleColumns.Count > 0
            && rule.AutomationRuleColumns.All(c => c.ColumnId != task.ColumnId))
            return false;

        if (rule.ActionType == AutomationActionTypes.AddLabels)
            return true;

        if (rule.AutomationRuleLabels.Count > 0
            && !task.Labels.Any(l => rule.AutomationRuleLabels.Any(rl => rl.LabelId == l.LabelId)))
            return false;

        return true;
    }

    private async Task<int> ApplyActionsAsync(AutomationRule rule, TaskItem task, string triggerType, List<string> messages, CancellationToken cancellationToken)
    {
        var applied = 0;

        switch (rule.ActionType)
        {
            case AutomationActionTypes.AutoAssign:
            {
                if (string.IsNullOrWhiteSpace(rule.AutoAssignUserId))
                    break;

                var assignees = _unitOfWork.Repository<TaskAssignee>();
                if (await assignees.AnyAsync(a => a.TaskId == task.Id && a.UserId == rule.AutoAssignUserId))
                    break;

                await assignees.AddAsync(new TaskAssignee
                {
                    TaskId = task.Id,
                    UserId = rule.AutoAssignUserId,
                    AssignedAt = DateTime.UtcNow,
                });

                applied++;
                messages.Add($"Rule '{rule.Name}': assigned '{task.Title}' to {DisplayNameOf(rule)}.");
                break;
            }

            case AutomationActionTypes.MoveToColumn:
            {
                var target = rule.AutomationRuleColumns
                    .OrderBy(c => c.BoardColumn?.Position ?? 0)
                    .FirstOrDefault();

                if (target == null || target.ColumnId == task.ColumnId)
                    break;

                var position = await _taskRepository.GetNextBoardPositionAsync(target.ColumnId);
                task.ColumnId = target.ColumnId;
                task.BoardPosition = position;
                task.LastModifiedAt = DateTime.UtcNow;
                _taskRepository.Update(task);

                applied++;
                messages.Add($"Rule '{rule.Name}': moved '{task.Title}' to {target.BoardColumn?.Name ?? "the target column"}.");
                break;
            }

            case AutomationActionTypes.AddLabels:
            {
                var taskLabels = _unitOfWork.Repository<TaskLabel>();
                foreach (var link in rule.AutomationRuleLabels)
                {
                    if (await taskLabels.AnyAsync(l => l.TaskId == task.Id && l.LabelId == link.LabelId))
                        continue;

                    await taskLabels.AddAsync(new TaskLabel { TaskId = task.Id, LabelId = link.LabelId });
                    applied++;
                    messages.Add($"Rule '{rule.Name}': added label '{link.Label?.Name ?? link.LabelId.ToString()}' to '{task.Title}'.");
                }

                break;
            }

            case AutomationActionTypes.Notify:
            {
                var recipient = !string.IsNullOrWhiteSpace(rule.AutoAssignUserId) ? rule.AutoAssignUserId : task.CreatedById;
                if (string.IsNullOrWhiteSpace(recipient))
                    break;

                var key = $"{rule.Id}:{task.Id}:{triggerType}";
                var now = DateTime.UtcNow;
                if (HandledNotifications.TryGetValue(key, out var last) && last.Date == now.Date)
                    break;

                HandledNotifications[key] = now;

                await _unitOfWork.Repository<Notification>().AddAsync(new Notification
                {
                    UserId = recipient,
                    TaskId = task.Id,
                    Type = "Automation",
                    MessageText = Truncate($"Rule '{rule.Name}' ran on '{task.Title}'.", 500),
                    CreatedAt = now,
                });

                applied++;
                messages.Add($"Rule '{rule.Name}': notified the assignee about '{task.Title}'.");
                break;
            }

            case AutomationActionTypes.CallWebhook:
            {
                if (rule.Webhook == null || !rule.Webhook.IsActive)
                {
                    messages.Add($"Rule '{rule.Name}': the webhook is missing or paused, nothing was sent.");
                    break;
                }

                var result = await _webhookDispatchService.SendAsync(rule.Webhook, EventNameFor(triggerType), new
                {
                    ruleId = rule.Id,
                    ruleName = rule.Name,
                    taskId = task.Id,
                    taskTitle = task.Title,
                    trigger = triggerType,
                }, cancellationToken);

                if (result.Succeeded)
                    applied++;

                messages.Add($"Rule '{rule.Name}': webhook '{rule.Webhook.Name}' {result.StatusText}");
                break;
            }
        }

        return applied;
    }

    private static string DisplayNameOf(AutomationRule rule)
    {
        if (rule.AutoAssignUser == null)
            return rule.AutoAssignUserId ?? "the chosen user";

        var name = $"{rule.AutoAssignUser.FirstName} {rule.AutoAssignUser.LastName}".Trim();
        return string.IsNullOrWhiteSpace(name) ? rule.AutoAssignUser.UserName ?? "the chosen user" : name;
    }

    private static string EventNameFor(string triggerType) => triggerType switch
    {
        AutomationTriggerTypes.TaskCreated => WebhookEventNames.TaskCreated,
        AutomationTriggerTypes.TaskStatusChanged => WebhookEventNames.TaskMoved,
        AutomationTriggerTypes.AllSubtasksCompleted => WebhookEventNames.TaskUpdated,
        AutomationTriggerTypes.PriorityChanged => WebhookEventNames.TaskUpdated,
        _ => WebhookEventNames.TaskUpdated,
    };

    private static string Truncate(string value, int maxLength)
        => value.Length <= maxLength ? value : value[..maxLength];

    private static void CleanupHandledNotifications()
    {
        if (DateTime.UtcNow - _lastCleanup < TimeSpan.FromHours(6))
            return;

        _lastCleanup = DateTime.UtcNow;
        foreach (var pair in HandledNotifications)
        {
            if (DateTime.UtcNow - pair.Value > TimeSpan.FromDays(7))
                HandledNotifications.TryRemove(pair.Key, out _);
        }
    }
}
