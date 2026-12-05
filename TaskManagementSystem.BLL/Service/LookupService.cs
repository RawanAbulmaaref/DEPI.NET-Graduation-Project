using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.BLL.DTOs.Lookup;
using TaskManagementSystem.BLL.Service.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class LookupService : ILookupService
{
    private readonly IProjectRepository _projectRepository;
    private readonly ITaskItemRepository _taskRepository;
    private readonly IApplicationUserRepository _userRepository;
    private readonly ILabelRepository _labelRepository;
    private readonly IBoardColumnRepository _columnRepository;
    private readonly IWebhookRepository _webhookRepository;

    public LookupService(
        IProjectRepository projectRepository,
        ITaskItemRepository taskRepository,
        IApplicationUserRepository userRepository,
        ILabelRepository labelRepository,
        IBoardColumnRepository columnRepository,
        IWebhookRepository webhookRepository)
    {
        _projectRepository = projectRepository;
        _taskRepository = taskRepository;
        _userRepository = userRepository;
        _labelRepository = labelRepository;
        _columnRepository = columnRepository;
        _webhookRepository = webhookRepository;
    }

    public async Task<IReadOnlyList<ProjectOptionDto>> GetProjectsAsync(CancellationToken cancellationToken = default)
        => await _projectRepository.Query(true)
            .Where(p => !p.IsArchived)
            .OrderBy(p => p.Name)
            .Select(p => new ProjectOptionDto(p.Id, p.Name))
            .ToListAsync(cancellationToken);

    public async Task<ProjectOptionDto?> GetProjectAsync(int projectId, CancellationToken cancellationToken = default)
        => await _projectRepository.Query(true)
            .Where(p => p.Id == projectId)
            .Select(p => new ProjectOptionDto(p.Id, p.Name))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<int?> GetDefaultProjectIdAsync(CancellationToken cancellationToken = default)
        => await _projectRepository.Query(true)
            .Where(p => !p.IsArchived)
            .OrderBy(p => p.Id)
            .Select(p => (int?)p.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<TaskOptionDto>> GetTasksAsync(int? projectId, CancellationToken cancellationToken = default)
    {
        var query = _taskRepository.Query(true).Where(t => !t.IsArchived);

        if (projectId.HasValue)
            query = query.Where(t => t.Column.Board.ProjectId == projectId.Value);

        return await query
            .OrderBy(t => t.Title)
            .Select(t => new TaskOptionDto(
                t.Id,
                t.Title,
                t.Column.Board.Project.Name,
                t.EstimatedHours))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<UserOptionDto>> GetUsersAsync(CancellationToken cancellationToken = default)
    {
        var users = await _userRepository.Query(true)
            .OrderBy(u => u.FirstName).ThenBy(u => u.LastName)
            .ToListAsync(cancellationToken);

        return users
            .Select(u => new UserOptionDto(u.Id, DisplayNameOf(u)))
            .ToList();
    }

    public async Task<IReadOnlyList<LabelOptionDto>> GetLabelsAsync(int projectId, CancellationToken cancellationToken = default)
    {
        var labels = await _labelRepository.GetByProjectAsync(projectId);
        return labels.Select(l => new LabelOptionDto(l.Id, l.Name, l.Color)).ToList();
    }

    public async Task<IReadOnlyList<ColumnOptionDto>> GetColumnsAsync(int projectId, CancellationToken cancellationToken = default)
        => await _columnRepository.Query(true)
            .Where(c => c.Board.ProjectId == projectId)
            .OrderBy(c => c.BoardId).ThenBy(c => c.Position)
            .Select(c => new ColumnOptionDto(c.Id, c.Name, c.Board.Name))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<WebhookOptionDto>> GetWebhooksAsync(int projectId, CancellationToken cancellationToken = default)
    {
        var webhooks = await _webhookRepository.GetByProjectAsync(projectId);
        return webhooks.Select(w => new WebhookOptionDto(w.Id, w.Name, w.TargetUrl)).ToList();
    }

    private static string DisplayNameOf(ApplicationUser user)
    {
        var name = $"{user.FirstName} {user.LastName}".Trim();
        if (!string.IsNullOrWhiteSpace(name))
            return name;

        return user.UserName ?? user.Email ?? user.Id;
    }
}
