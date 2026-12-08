using TaskManagementSystem.BLL.DTOs.Lookup;

namespace TaskManagementSystem.BLL.Interfaces;

public interface ILookupService
{
    Task<IReadOnlyList<ProjectOptionDto>> GetProjectsAsync(CancellationToken cancellationToken = default);
    Task<ProjectOptionDto?> GetProjectAsync(int projectId, CancellationToken cancellationToken = default);
    Task<int?> GetDefaultProjectIdAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TaskOptionDto>> GetTasksAsync(int? projectId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserOptionDto>> GetUsersAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LabelOptionDto>> GetLabelsAsync(int projectId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ColumnOptionDto>> GetColumnsAsync(int projectId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WebhookOptionDto>> GetWebhooksAsync(int projectId, CancellationToken cancellationToken = default);
}
