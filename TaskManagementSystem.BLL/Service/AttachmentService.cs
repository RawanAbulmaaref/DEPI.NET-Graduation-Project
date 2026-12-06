
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class AttachmentService : IAttachmentService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAttachmentRepository _attachmentRepository;
    private readonly ITaskItemRepository _taskRepository;
    private readonly ICommentRepository _commentRepository;
    private readonly IActivityLogEntryService _activityLogService;

    public AttachmentService(
        IUnitOfWork unitOfWork,
        IAttachmentRepository attachmentRepository,
        ITaskItemRepository taskRepository,
        ICommentRepository commentRepository,
        IActivityLogEntryService activityLogService)
    {
        _unitOfWork = unitOfWork;
        _attachmentRepository = attachmentRepository;
        _taskRepository = taskRepository;
        _commentRepository = commentRepository;
        _activityLogService = activityLogService;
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

        return await _attachmentRepository.GetByIdAsync(attachmentId);
    }

    public async Task<Attachment> UploadAsync(Attachment attachment)
    {
        if (attachment is null)
            throw new ArgumentNullException(nameof(attachment));

        if (string.IsNullOrWhiteSpace(attachment.UploadedById))
            throw new ArgumentException("Uploader ID is required.");

        if (string.IsNullOrWhiteSpace(attachment.FileName))
            throw new ArgumentException("File name is required.");

        if (string.IsNullOrWhiteSpace(attachment.ContentType))
            throw new ArgumentException("Content type is required.");

        if (attachment.FileContent is null || attachment.FileContent.Length == 0)
            throw new ArgumentException("File content is required.");

        if (attachment.FileSizeBytes <= 0 ||
            attachment.FileSizeBytes != attachment.FileContent.Length)
            throw new ArgumentException("Invalid file size.");

        if (attachment.TaskId.HasValue == attachment.CommentId.HasValue)
            throw new ArgumentException(
                "Attachment must belong to either a task or a comment.");

        int taskId;

        if (attachment.CommentId.HasValue)
        {
            var comment = await _commentRepository.GetWithRepliesAsync(
                attachment.CommentId.Value);

            if (comment is null)
                throw new ArgumentException("Comment was not found.");

            taskId = comment.TaskId;
        }
        else
        {
            taskId = attachment.TaskId!.Value;
        }

        var task = await _taskRepository.GetDetailsAsync(taskId);

        if (task is null)
            throw new ArgumentException("Task was not found.");

        attachment.FileName = attachment.FileName.Trim();
        attachment.ContentType = attachment.ContentType.Trim();
        attachment.UploadedAt = DateTime.UtcNow;

        await _attachmentRepository.AddAsync(attachment);
        await _unitOfWork.SaveChangesAsync();

        await _activityLogService.CreateAsync(new ActivityLogEntry
        {
            UserId = attachment.UploadedById,
            TaskId = taskId,
            ProjectId = task.Column?.Board?.ProjectId,
            ActionType = "Attachment Uploaded",
            Description = $"File '{attachment.FileName}' was uploaded.",
            EntityName = "Attachment",
            EntityId = attachment.Id
        });

        return attachment;
    }

    public async Task<bool> DeleteAsync(
        int attachmentId,
        string deletedByUserId)
    {
        if (attachmentId <= 0)
            throw new ArgumentException("Invalid attachment ID.", nameof(attachmentId));

        if (string.IsNullOrWhiteSpace(deletedByUserId))
            throw new ArgumentException("Deleting user ID is required.");

        var attachment = await _attachmentRepository.GetByIdAsync(attachmentId);

        if (attachment is null)
            return false;

        int? taskId = attachment.TaskId;

        if (attachment.CommentId.HasValue)
        {
            var comment = await _commentRepository.GetWithRepliesAsync(
                attachment.CommentId.Value);

            taskId = comment?.TaskId;
        }

        var task = taskId.HasValue
            ? await _taskRepository.GetDetailsAsync(taskId.Value)
            : null;

        var activity = new ActivityLogEntry
        {
            UserId = deletedByUserId.Trim(),
            TaskId = taskId,
            ProjectId = task?.Column?.Board?.ProjectId,
            ActionType = "Attachment Deleted",
            Description = $"File '{attachment.FileName}' was deleted.",
            EntityName = "Attachment",
            EntityId = attachment.Id
        };

        _attachmentRepository.Remove(attachment);
        await _unitOfWork.SaveChangesAsync();

        await _activityLogService.CreateAsync(activity);

        return true;
    }
}

