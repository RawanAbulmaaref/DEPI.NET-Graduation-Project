using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.DAL.Seed;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class AutomationRuleService : IAutomationRuleService
{
    private readonly IAutomationRuleRepository _rules;
    private readonly IAutomationRuleLabelRepository _ruleLabels;
    private readonly IAutomationRuleColumnRepository _ruleColumns;
    private readonly IWebhookRepository _webhooks;
    private readonly ILabelRepository _labels;
    private readonly IProjectRepository _projects;
    private readonly IPermissionChecker _permissions;
    private readonly IUnitOfWork _uow;

    public AutomationRuleService(IAutomationRuleRepository rules,
                                 IAutomationRuleLabelRepository ruleLabels,
                                 IAutomationRuleColumnRepository ruleColumns,
                                 IWebhookRepository webhooks,
                                 ILabelRepository labels,
                                 IProjectRepository projects,
                                 IPermissionChecker permissions,
                                 IUnitOfWork uow)
    {
        _rules = rules;
        _ruleLabels = ruleLabels;
        _ruleColumns = ruleColumns;
        _webhooks = webhooks;
        _labels = labels;
        _projects = projects;
        _permissions = permissions;
        _uow = uow;
    }

    public async Task<IReadOnlyList<AutomationRuleDto>> GetByProjectAsync(string userId, int projectId)
    {
        if (!await CanManageProjectAsync(userId, projectId))
            return new List<AutomationRuleDto>();

        var items = await _rules.GetByProjectAsync(projectId);
        return items.Select(ToDto).ToList();
    }

    public async Task<AutomationRuleDto?> GetAsync(string userId, int ruleId)
    {
        var rule = await _rules.GetWithDetailsAsync(ruleId);
        if (rule == null || !await CanManageProjectAsync(userId, rule.ProjectId))
            return null;

        return ToDto(rule);
    }

    public async Task<AutomationRuleOptionsDto?> GetFormOptionsAsync(string userId, int projectId)
    {
        var project = await _projects.GetByIdAsync(projectId);
        if (project == null || !await CanManageProjectAsync(userId, projectId))
            return null;

        var labels = await _labels.GetByProjectAsync(projectId);

        var columns = await _uow.Repository<BoardColumn>().Query(asNoTracking: true)
            .Where(c => c.Board.ProjectId == projectId)
            .OrderBy(c => c.Board.Name).ThenBy(c => c.Position)
            .Select(c => new ColumnOptionDto { Id = c.Id, Name = c.Name, BoardName = c.Board.Name })
            .ToListAsync();

        var webhooks = (await _webhooks.GetByProjectAsync(projectId))
            .Select(w => new ProjectOptionDto { Id = w.Id, Name = w.Name })
            .ToList();

        // People who can be auto-assigned: the workspace owner + active members of the workspace's teams
        var members = await _uow.Repository<TeamMembership>().Query(asNoTracking: true)
            .Where(m => m.Status == "Active" && m.Team.WorkspaceId == project.WorkspaceId)
            .Select(m => new UserOptionDto
            {
                Id = m.UserId,
                Name = (m.User.FirstName + " " + m.User.LastName).Trim()
            })
            .ToListAsync();

        var owner = await _uow.Repository<Workspace>().Query(asNoTracking: true)
            .Where(w => w.Id == project.WorkspaceId)
            .Select(w => new UserOptionDto
            {
                Id = w.OwnerId,
                Name = (w.Owner.FirstName + " " + w.Owner.LastName).Trim()
            })
            .FirstOrDefaultAsync();
        if (owner != null) members.Add(owner);

        return new AutomationRuleOptionsDto
        {
            Labels = labels.Select(l => new LabelOptionDto { Id = l.Id, Name = l.Name, Color = l.Color }).ToList(),
            Columns = columns,
            Webhooks = webhooks,
            Users = members.GroupBy(u => u.Id).Select(g => g.First())
                           .OrderBy(u => u.Name).ToList()
        };
    }

    public async Task<ServiceResult<int>> CreateAsync(string userId, AutomationRuleFormDto form)
    {
        if (!await CanManageProjectAsync(userId, form.ProjectId))
            return ServiceResult<int>.Fail("You do not have permission to manage automation in this project.");

        var error = await ValidateAsync(form.ProjectId, form, null);
        if (error != null) return ServiceResult<int>.Fail(error.Error!, error.ErrorField);

        var rule = new AutomationRule
        {
            ProjectId = form.ProjectId,
            Name = form.Name.Trim(),
            CreatedAt = DateTime.UtcNow,
            AutomationRuleLabels = form.LabelIds.Distinct()
                .Select(id => new AutomationRuleLabel { LabelId = id }).ToList(),
            AutomationRuleColumns = form.ColumnIds.Distinct()
                .Select(id => new AutomationRuleColumn { ColumnId = id }).ToList()
        };
        Apply(rule, form);

        await _rules.AddAsync(rule);
        await _uow.SaveChangesAsync();
        return ServiceResult<int>.Ok(rule.Id);
    }

    public async Task<ServiceResult> UpdateAsync(string userId, int ruleId, AutomationRuleFormDto form)
    {
        var rule = await _rules.GetWithDetailsAsync(ruleId);
        if (rule == null || !await CanManageProjectAsync(userId, rule.ProjectId))
            return ServiceResult.Fail("Rule not found.");

        var error = await ValidateAsync(rule.ProjectId, form, ruleId);
        if (error != null) return error;

        rule.Name = form.Name.Trim();
        Apply(rule, form);

        // Labels: only add / remove what changed (the key is RuleId + LabelId)
        var newLabels = form.LabelIds.Distinct().ToHashSet();
        foreach (var old in rule.AutomationRuleLabels.Where(x => !newLabels.Contains(x.LabelId)).ToList())
            _ruleLabels.Remove(old);
        var haveLabels = rule.AutomationRuleLabels.Select(x => x.LabelId).ToHashSet();
        foreach (var id in newLabels.Where(id => !haveLabels.Contains(id)))
            rule.AutomationRuleLabels.Add(new AutomationRuleLabel { RuleId = ruleId, LabelId = id });

        // Columns: same
        var newColumns = form.ColumnIds.Distinct().ToHashSet();
        foreach (var old in rule.AutomationRuleColumns.Where(x => !newColumns.Contains(x.ColumnId)).ToList())
            _ruleColumns.Remove(old);
        var haveColumns = rule.AutomationRuleColumns.Select(x => x.ColumnId).ToHashSet();
        foreach (var id in newColumns.Where(id => !haveColumns.Contains(id)))
            rule.AutomationRuleColumns.Add(new AutomationRuleColumn { RuleId = ruleId, ColumnId = id });

        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> SetEnabledAsync(string userId, int ruleId, bool isEnabled)
    {
        var rule = await _rules.GetByIdAsync(ruleId);
        if (rule == null || !await CanManageProjectAsync(userId, rule.ProjectId))
            return ServiceResult.Fail("Rule not found.");

        rule.IsEnabled = isEnabled;
        _rules.Update(rule);
        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(string userId, int ruleId)
    {
        var rule = await _rules.GetByIdAsync(ruleId);
        if (rule == null || !await CanManageProjectAsync(userId, rule.ProjectId))
            return ServiceResult.Fail("Rule not found.");

        // Label and column links are deleted by the cascade
        _rules.Remove(rule);
        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    // ---------- helpers ----------

    // Copies the simple fields. Fields that do not belong to the chosen trigger / action are cleared.
    private static void Apply(AutomationRule rule, AutomationRuleFormDto form)
    {
        rule.TriggerType = form.TriggerType;
        rule.ActionType = form.ActionType;
        rule.IsEnabled = form.IsEnabled;
        rule.DueDateLeadMinutes = form.TriggerType == AutomationTriggers.TaskDueSoon
            ? form.DueDateLeadMinutes : null;
        rule.WebhookId = form.ActionType == AutomationActions.CallWebhook
            ? form.WebhookId : null;
        rule.AutoAssignUserId = form.ActionType == AutomationActions.AssignUser
            ? form.AutoAssignUserId : null;
    }

    private async Task<ServiceResult?> ValidateAsync(int projectId, AutomationRuleFormDto form, int? excludeRuleId)
    {
        var name = (form.Name ?? string.Empty).Trim();
        if (name.Length == 0) return ServiceResult.Fail("Rule name is required.", "Name");
        if (name.Length > 100) return ServiceResult.Fail("Name can be up to 100 characters.", "Name");
        if (await _rules.NameExistsInProjectAsync(projectId, name, excludeRuleId))
            return ServiceResult.Fail("A rule with this name already exists in the project.", "Name");

        if (!AutomationTriggers.All.Contains(form.TriggerType))
            return ServiceResult.Fail("Choose a valid trigger.", "TriggerType");
        if (!AutomationActions.All.Contains(form.ActionType))
            return ServiceResult.Fail("Choose a valid action.", "ActionType");

        if (form.TriggerType == AutomationTriggers.TaskDueSoon
            && (form.DueDateLeadMinutes is null or <= 0 or > 60 * 24 * 30))
            return ServiceResult.Fail("Enter how many minutes before the due date (1 to 43200).", "DueDateLeadMinutes");

        // Webhook must belong to the same project
        if (form.ActionType == AutomationActions.CallWebhook)
        {
            if (!form.WebhookId.HasValue)
                return ServiceResult.Fail("Choose the webhook to call.", "WebhookId");
            var webhook = await _webhooks.GetByIdAsync(form.WebhookId.Value);
            if (webhook == null || webhook.ProjectId != projectId)
                return ServiceResult.Fail("Webhook not found in this project.", "WebhookId");
        }

        // The user to auto-assign must exist
        if (form.ActionType == AutomationActions.AssignUser)
        {
            if (string.IsNullOrWhiteSpace(form.AutoAssignUserId))
                return ServiceResult.Fail("Choose the user to assign.", "AutoAssignUserId");
            var userExists = await _uow.Repository<ApplicationUser>()
                .AnyAsync(u => u.Id == form.AutoAssignUserId);
            if (!userExists)
                return ServiceResult.Fail("User not found.", "AutoAssignUserId");
        }

        // Labels must belong to the project
        var labelIds = (form.LabelIds ?? new List<int>()).Distinct().ToList();
        if (labelIds.Count > 0)
        {
            var labels = await _labels.GetByIdsAsync(labelIds);
            if (labels.Count != labelIds.Count || labels.Any(l => l.ProjectId != projectId))
                return ServiceResult.Fail("One of the labels does not belong to this project.", "LabelIds");
        }

        // Columns must belong to a board of the project
        var columnIds = (form.ColumnIds ?? new List<int>()).Distinct().ToList();
        if (columnIds.Count > 0)
        {
            var found = await _uow.Repository<BoardColumn>().Query(asNoTracking: true)
                .CountAsync(c => columnIds.Contains(c.Id) && c.Board.ProjectId == projectId);
            if (found != columnIds.Count)
                return ServiceResult.Fail("One of the columns does not belong to this project.", "ColumnIds");
        }

        return null;
    }

    private static AutomationRuleDto ToDto(AutomationRule r) => new()
    {
        Id = r.Id,
        ProjectId = r.ProjectId,
        Name = r.Name,
        TriggerType = r.TriggerType,
        ActionType = r.ActionType,
        DueDateLeadMinutes = r.DueDateLeadMinutes,
        IsEnabled = r.IsEnabled,
        CreatedAt = r.CreatedAt,
        WebhookId = r.WebhookId,
        WebhookName = r.Webhook?.Name,
        AutoAssignUserId = r.AutoAssignUserId,
        LabelIds = r.AutomationRuleLabels.Select(x => x.LabelId).ToList(),
        ColumnIds = r.AutomationRuleColumns.Select(x => x.ColumnId).ToList()
    };

    private async Task<bool> CanManageProjectAsync(string userId, int projectId)
    {
        var project = await _projects.GetByIdAsync(projectId);
        if (project == null) return false;
        return await _permissions.HasPermissionAsync(userId, PermissionNames.AutomationManage,
                                                     workspaceId: project.WorkspaceId);
    }
}
