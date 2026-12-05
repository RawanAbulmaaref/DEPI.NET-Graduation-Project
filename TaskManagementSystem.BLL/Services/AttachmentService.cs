
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Services;

public class AttachmentService : IAttachmentService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAttachmentRepository _attachmentRepository;

    public AttachmentService(
        IUnitOfWork unitOfWork,
        IAttachmentRepository attachmentRepository)
    {
        _unitOfWork = unitOfWork;
        _attachmentRepository = attachmentRepository;
    }

    public async Task<IReadOnlyList<Attachment>> GetByTaskAsync(int taskId)
    {
        if (taskId <= 0)
            throw new ArgumentException("Invalid task ID.", nameof(taskId));

        return await _attachmentRepository.GetByTaskAsync(taskId);
    }

    public async Task<IReadOnlyList<Attachment>> GetByCommentAsync(int commentId)
    {
        if (commentId <= 0)
            throw new ArgumentException("Invalid comment ID.", nameof(commentId));

        return await _attachmentRepository.GetByCommentAsync(commentId);
    }

    public async Task<Attachment?> GetByIdAsync(int attachmentId)
    {
        if (attachmentId <= 0)
            throw new ArgumentException("Invalid attachment ID.", nameof(attachmentId));

        return await _unitOfWork.Repository<Attachment>()
            .GetByIdAsync(attachmentId);
    }

    public async Task<Attachment> UploadAsync(Attachment attachment)
    {
        ArgumentNullException.ThrowIfNull(attachment);

        if (string.IsNullOrWhiteSpace(attachment.UploadedById))
            throw new ArgumentException("Uploader ID is required.");

        if (string.IsNullOrWhiteSpace(attachment.FileName))
            throw new ArgumentException("File name is required.");

        if (string.IsNullOrWhiteSpace(attachment.ContentType))
            throw new ArgumentException("Content type is required.");

        if (attachment.FileContent is null || attachment.FileContent.Length == 0)
            throw new ArgumentException("File content cannot be empty.");

        if (attachment.FileSizeBytes != attachment.FileContent.LongLength)
            throw new ArgumentException("File size does not match the actual content size.");

        // An attachment must belong to either a task or a comment, not both.
        if ((attachment.TaskId.HasValue && attachment.CommentId.HasValue) ||
            (!attachment.TaskId.HasValue && !attachment.CommentId.HasValue))
        {
            throw new ArgumentException(
                "An attachment must be linked to exactly one task or comment.");
        }

        if (attachment.TaskId.HasValue && attachment.TaskId.Value <= 0)
            throw new ArgumentException("Invalid task ID.");

        if (attachment.CommentId.HasValue && attachment.CommentId.Value <= 0)
            throw new ArgumentException("Invalid comment ID.");

        attachment.FileName = attachment.FileName.Trim();
        attachment.ContentType = attachment.ContentType.Trim();
        attachment.UploadedAt = DateTime.UtcNow;

        await _unitOfWork.Repository<Attachment>()
            .AddAsync(attachment);

        await _unitOfWork.SaveChangesAsync();

        return attachment;
    }

    public async Task<bool> DeleteAsync(int attachmentId)
    {
        if (attachmentId <= 0)
            throw new ArgumentException("Invalid attachment ID.", nameof(attachmentId));

        var repository = _unitOfWork.Repository<Attachment>();

        var attachment = await repository.GetByIdAsync(attachmentId);

        if (attachment is null)
            return false;

        repository.Remove(attachment);

        await _unitOfWork.SaveChangesAsync();

        return true;
    }
}
