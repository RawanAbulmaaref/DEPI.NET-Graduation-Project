using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Interfaces;

// Needs the Automation.Manage permission in the project's workspace.
public interface IWebhookService
{
    Task<IReadOnlyList<WebhookDto>> GetByProjectAsync(string userId, int projectId);
    Task<WebhookDto?> GetAsync(string userId, int webhookId);

    Task<ServiceResult<int>> CreateAsync(string userId, WebhookFormDto form);
    Task<ServiceResult> UpdateAsync(string userId, int webhookId, WebhookFormDto form);
    Task<ServiceResult> SetActiveAsync(string userId, int webhookId, bool isActive);
    Task<ServiceResult> DeleteAsync(string userId, int webhookId);
}
