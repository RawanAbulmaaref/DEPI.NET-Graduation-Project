using TaskManagementSystem.BLL.Common;
using TaskManagementSystem.BLL.DTOs.Automation;
using TaskManagementSystem.BLL.DTOs.Lookup;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;
using TaskManagementSystem.BLL.DTOs;
using LabelOptionDto = TaskManagementSystem.BLL.DTOs.Lookup.LabelOptionDto;
using ColumnOptionDto = TaskManagementSystem.BLL.DTOs.Lookup.ColumnOptionDto;


namespace TaskManagementSystem.BLL.Service;

public class AutomationRuleService : IAutomationRuleService
{
    private const int MaxNameLength = 200;
    private const int MaxDueDateLeadMinutes = 60 * 24 * 30;

    private readonly IUnitOfWork _unitOfWork;
    private readonly IAutomationRuleRepository _ruleRepository;
    private readonly IAutomationRuleLabelRepository _ruleLabelRepository;
    private readonly IAutomationRuleColumnRepository _ruleColumnRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly IApplicationUserRepository _userRepository;
    private readonly IWebhookRepository _webhookRepository;
    private readonly ILabelRepository _labelRepository;
    private readonly IBoardColumnRepository _columnRepository;

    public AutomationRuleService(
        IUnitOfWork unitOfWork,
        IAutomationRuleRepository ruleRepository,
        IAutomationRuleLabelRepository ruleLabelRepository,
        IAutomationRuleColumnRepository ruleColumnRepository,
        IProjectRepository projectRepository,
        IApplicationUserRepository userRepository,
        IWebhookRepository webhookRepository,
        ILabelRepository labelRepository,
        IBoardColumnRepository columnRepository)
    {
        _unitOfWork = unitOfWork;
        _ruleRepository = ruleRepository;
        _ruleLabelRepository = ruleLabelRepository;
        _ruleColumnRepository = ruleColumnRepository;
        _projectRepository = projectRepository;
        _userRepository = userRepository;
        _webhookRepository = webhookRepository;
        _labelRepository = labelRepository;
        _columnRepository = columnRepository;
    }

    public async Task<IReadOnlyList<AutomationRuleDto>> GetByProjectAsync(int projectId, CancellationToken cancellationToken = default)
    {
        var rules = await _ruleRepository.GetByProjectAsync(projectId);
        var projectName = (await _projectRepository.GetByIdAsync(projectId))?.Name ?? string.Empty;

        return rules.Select(r => Map(r, projectName)).ToList();
    }

    public async Task<AutomationRuleDto?> GetAsync(int ruleId, CancellationToken cancellationToken = default)
    {
        var rule = await _ruleRepository.GetDetailsAsync(ruleId);
        if (rule == null)
            return null;

        var projectName = (await _projectRepository.GetByIdAsync(rule.ProjectId))?.Name ?? string.Empty;
        return Map(rule, projectName);
    }

    public async Task<ServiceResult<AutomationRuleDto>> CreateAsync(AutomationRuleInputDto input, CancellationToken cancellationToken = default)
    {
        var validation = await ValidateAsync(input, null, cancellationToken);
        if (!validation.Succeeded)
            return ServiceResult<AutomationRuleDto>.Failure(validation.Error!);

        var rule = new AutomationRule
        {
            ProjectId = input.ProjectId,
            Name = input.Name.Trim(),
            TriggerType = input.TriggerType,
            ActionType = input.ActionType,
            DueDateLeadMinutes = input.DueDateLeadMinutes,
            AutoAssignUserId = string.IsNullOrWhiteSpace(input.AutoAssignUserId) ? null : input.AutoAssignUserId,
            WebhookId = input.WebhookId,
            IsEnabled = input.IsEnabled,
            CreatedAt = DateTime.UtcNow,
        };

        await _ruleRepository.AddAsync(rule);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await ReplaceLinksAsync(rule.Id, input, cancellationToken);

        var dto = await GetAsync(rule.Id, cancellationToken);
        return dto == null
            ? ServiceResult<AutomationRuleDto>.Failure("The rule was saved but could not be read back.")
            : ServiceResult<AutomationRuleDto>.Success(dto);
    }

    public async Task<ServiceResult<AutomationRuleDto>> UpdateAsync(int ruleId, AutomationRuleInputDto input, CancellationToken cancellationToken = default)
    {
        var rule = await _ruleRepository.GetByIdAsync(ruleId);
        if (rule == null)
            return ServiceResult<AutomationRuleDto>.Failure("That automation rule no longer exists.");

        var validation = await ValidateAsync(input, ruleId, cancellationToken);
        if (!validation.Succeeded)
            return ServiceResult<AutomationRuleDto>.Failure(validation.Error!);

        rule.Name = input.Name.Trim();
        rule.TriggerType = input.TriggerType;
        rule.ActionType = input.ActionType;
        rule.DueDateLeadMinutes = input.DueDateLeadMinutes;
        rule.AutoAssignUserId = string.IsNullOrWhiteSpace(input.AutoAssignUserId) ? null : input.AutoAssignUserId;
        rule.WebhookId = input.WebhookId;
        rule.IsEnabled = input.IsEnabled;

        _ruleRepository.Update(rule);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await ReplaceLinksAsync(ruleId, input, cancellationToken);

        var dto = await GetAsync(ruleId, cancellationToken);
        return dto == null
            ? ServiceResult<AutomationRuleDto>.Failure("The rule was saved but could not be read back.")
            : ServiceResult<AutomationRuleDto>.Success(dto);
    }

    public async Task<ServiceResult> SetEnabledAsync(int ruleId, bool isEnabled, CancellationToken cancellationToken = default)
    {
        var rule = await _ruleRepository.GetByIdAsync(ruleId);
        if (rule == null)
            return ServiceResult.Failure("That automation rule no longer exists.");

        rule.IsEnabled = isEnabled;
        _ruleRepository.Update(rule);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int ruleId, CancellationToken cancellationToken = default)
    {
        var rule = await _ruleRepository.GetByIdAsync(ruleId);
        if (rule == null)
            return ServiceResult.Failure("That automation rule no longer exists.");

        await _ruleLabelRepository.RemoveAllByRuleAsync(ruleId);
        await _ruleColumnRepository.RemoveAllByRuleAsync(ruleId);
        _ruleRepository.Remove(rule);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    private async Task ReplaceLinksAsync(int ruleId, AutomationRuleInputDto input, CancellationToken cancellationToken)
    {
        await _ruleLabelRepository.RemoveAllByRuleAsync(ruleId);
        await _ruleColumnRepository.RemoveAllByRuleAsync(ruleId);

        if (input.ActionType == AutomationActionTypes.AddLabels)
        {
            foreach (var labelId in input.LabelIds.Distinct())
            {
                await _ruleLabelRepository.AddAsync(new AutomationRuleLabel { RuleId = ruleId, LabelId = labelId });
            }
        }

        if (input.ActionType == AutomationActionTypes.MoveToColumn)
        {
            foreach (var columnId in input.ColumnIds.Distinct())
            {
                await _ruleColumnRepository.AddAsync(new AutomationRuleColumn { RuleId = ruleId, ColumnId = columnId });
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<ServiceResult> ValidateAsync(AutomationRuleInputDto input, int? excludeRuleId, CancellationToken cancellationToken)
    {
        if (input.ProjectId <= 0)
            return ServiceResult.Failure("Choose the project the rule belongs to.");

        if (await _projectRepository.GetByIdAsync(input.ProjectId) == null)
            return ServiceResult.Failure("That project was not found.");

        if (string.IsNullOrWhiteSpace(input.Name))
            return ServiceResult.Failure("Give the rule a name.");

        if (input.Name.Trim().Length > MaxNameLength)
            return ServiceResult.Failure($"The rule name cannot be longer than {MaxNameLength} characters.");

        if (!AutomationTriggerTypes.IsValid(input.TriggerType))
            return ServiceResult.Failure("Choose when the rule should run.");

        if (!AutomationActionTypes.IsValid(input.ActionType))
            return ServiceResult.Failure("Choose what the rule should do.");

        if (await _ruleRepository.NameExistsInProjectAsync(input.ProjectId, input.Name.Trim(), excludeRuleId))
            return ServiceResult.Failure("A rule with that name already exists in this project.");

        if (input.TriggerType == AutomationTriggerTypes.TaskDueDateApproaching)
        {
            if (input.DueDateLeadMinutes is null or <= 0)
                return ServiceResult.Failure("Enter how many minutes before the due date the rule should run.");

            if (input.DueDateLeadMinutes > MaxDueDateLeadMinutes)
                return ServiceResult.Failure("The lead time cannot be longer than 30 days.");
        }

        switch (input.ActionType)
        {
            case AutomationActionTypes.AutoAssign:
                if (string.IsNullOrWhiteSpace(input.AutoAssignUserId))
                    return ServiceResult.Failure("Choose the user the rule should assign the task to.");

                if (await _userRepository.GetByIdAsync(input.AutoAssignUserId) == null)
                    return ServiceResult.Failure("That user was not found.");
                break;

            case AutomationActionTypes.MoveToColumn:
                if (input.ColumnIds.Count == 0)
                    return ServiceResult.Failure("Choose the column the rule should move the task to.");

                var column = await _columnRepository.GetByIdAsync(input.ColumnIds[0]);
                if (column == null)
                    return ServiceResult.Failure("That column was not found.");
                break;

            case AutomationActionTypes.AddLabels:
                if (input.LabelIds.Count == 0)
                    return ServiceResult.Failure("Choose at least one label for the rule.");

                var labels = await _labelRepository.GetByIdsAsync(input.LabelIds);
                if (labels.Count != input.LabelIds.Distinct().Count())
                    return ServiceResult.Failure("One of the labels was not found.");
                break;

            case AutomationActionTypes.CallWebhook:
                if (input.WebhookId is null or <= 0)
                    return ServiceResult.Failure("Choose the webhook the rule should call.");

                var webhook = await _webhookRepository.GetByIdAsync(input.WebhookId.Value);
                if (webhook == null)
                    return ServiceResult.Failure("That webhook was not found.");
                break;
        }

        return ServiceResult.Success();
    }

    private static AutomationRuleDto Map(AutomationRule rule, string projectName)
        => new(
            rule.Id,
            rule.ProjectId,
            projectName,
            rule.Name,
            rule.TriggerType,
            rule.ActionType,
            rule.DueDateLeadMinutes,
            rule.AutoAssignUserId,
            rule.AutoAssignUser == null ? null : $"{rule.AutoAssignUser.FirstName} {rule.AutoAssignUser.LastName}".Trim(),
            rule.WebhookId,
            rule.Webhook?.Name,
            rule.IsEnabled,
            rule.CreatedAt,
            rule.AutomationRuleLabels
                .Select(l => new LabelOptionDto(l.LabelId, l.Label?.Name ?? string.Empty, l.Label?.Color ?? "#000000"))
                .ToList(),
            rule.AutomationRuleColumns
                .Select(c => new ColumnOptionDto(c.ColumnId, c.BoardColumn?.Name ?? string.Empty, string.Empty))
                .ToList());
}
