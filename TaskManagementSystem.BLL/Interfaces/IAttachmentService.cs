using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Interfaces;

public interface IAttachmentService
{
    Task<IReadOnlyList<Attachment>> GetByTaskAsync(int taskId);

    Task<IReadOnlyList<Attachment>> GetByCommentAsync(int commentId);

    Task<Attachment?> GetByIdAsync(int attachmentId);

    Task<Attachment> UploadAsync(Attachment attachment);

    Task<bool> DeleteAsync(int attachmentId, string deletedByUserId);
}