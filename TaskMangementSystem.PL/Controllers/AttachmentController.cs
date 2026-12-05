
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Seed;
using TaskManagementSystem.Domain.Entities;

namespace TaskMangementSystem.PL.Controllers;

[Authorize]
public class AttachmentController : Controller
{
    private const long MaxFileSize = 10 * 1024 * 1024;

    private static readonly Dictionary<string, string> AllowedFileTypes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = "application/pdf",
            [".png"] = "image/png",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".txt"] = "text/plain",
            [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
        };

    private readonly IAttachmentService _attachments;
    private readonly ITaskItemRepository _tasks;
    private readonly ICommentService _comments;
    private readonly IPermissionChecker _permissions;
    private readonly ICurrentUserService _user;

    public AttachmentController(
        IAttachmentService attachments,
        ITaskItemRepository tasks,
        ICommentService comments,
        IPermissionChecker permissions,
        ICurrentUserService user)
    {
        _attachments = attachments;
        _tasks = tasks;
        _comments = comments;
        _permissions = permissions;
        _user = user;
    }

    private string UserId => _user.UserId!;

    private async Task<bool> CanAccessTaskAsync(
        int taskId,
        string permission)
    {
        var task = await _tasks.GetDetailsAsync(taskId);

        if (task == null)
            return false;

        return await _permissions.HasPermissionAsync(
            UserId,
            permission,
            workspaceId: task.Column.Board.Project.WorkspaceId);
    }

    private async Task<int?> GetAttachmentTaskIdAsync(
        Attachment attachment)
    {
        if (attachment.TaskId.HasValue)
            return attachment.TaskId.Value;

        if (attachment.CommentId.HasValue)
        {
            var comment = await _comments.GetWithRepliesAsync(
                attachment.CommentId.Value);

            return comment?.TaskId;
        }

        return null;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(
        IFormFile file,
        int? taskId,
        int? commentId)
    {
        if ((taskId.HasValue && commentId.HasValue) ||
            (!taskId.HasValue && !commentId.HasValue))
        {
            return BadRequest(new
            {
                message = "Select either a task or a comment."
            });
        }

        int targetTaskId;

        if (taskId.HasValue)
        {
            targetTaskId = taskId.Value;
        }
        else
        {
            var comment = await _comments.GetWithRepliesAsync(
                commentId!.Value);

            if (comment == null)
                return NotFound();

            targetTaskId = comment.TaskId;
        }

        if (!await CanAccessTaskAsync(
            targetTaskId,
            PermissionNames.AttachmentUpload))
        {
            return Forbid();
        }

        if (file == null || file.Length == 0)
        {
            return BadRequest(new
            {
                message = "Please select a file."
            });
        }

        if (file.Length > MaxFileSize)
        {
            return BadRequest(new
            {
                message = "Maximum file size is 10 MB."
            });
        }

        var extension = Path.GetExtension(file.FileName);

        if (string.IsNullOrWhiteSpace(extension) ||
            !AllowedFileTypes.TryGetValue(extension, out var contentType))
        {
            return BadRequest(new
            {
                message = "This file type is not allowed."
            });
        }

        var fileName = Path.GetFileName(
            file.FileName.Replace('\\', '/'));

        if (string.IsNullOrWhiteSpace(fileName) ||
            fileName.Length > 260)
        {
            return BadRequest(new
            {
                message = "Invalid file name."
            });
        }

        using var memoryStream = new MemoryStream();

        await file.CopyToAsync(memoryStream);

        var attachment = new Attachment
        {
            TaskId = taskId,
            CommentId = commentId,
            UploadedById = UserId,
            FileName = fileName,
            ContentType = contentType,
            FileSizeBytes = memoryStream.Length,
            FileContent = memoryStream.ToArray(),
            UploadedAt = DateTime.UtcNow
        };

        try
        {
            await _attachments.UploadAsync(attachment);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }

        return Ok(new
        {
            message = "File uploaded successfully.",
            attachmentId = attachment.Id,
            fileName = attachment.FileName,
            fileSizeBytes = attachment.FileSizeBytes
        });
    }

    [HttpGet]
    public async Task<IActionResult> Download(int id)
    {
        var attachment = await _attachments.GetByIdAsync(id);

        if (attachment == null)
            return NotFound();

        var taskId = await GetAttachmentTaskIdAsync(attachment);

        if (!taskId.HasValue ||
            !await CanAccessTaskAsync(
                taskId.Value,
                PermissionNames.TaskView))
        {
            return NotFound();
        }

        return File(
            attachment.FileContent,
            attachment.ContentType,
            attachment.FileName);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var attachment = await _attachments.GetByIdAsync(id);

        if (attachment == null)
            return NotFound();

        if (attachment.UploadedById != UserId)
            return Forbid();

        var taskId = await GetAttachmentTaskIdAsync(attachment);

        if (!taskId.HasValue ||
            !await CanAccessTaskAsync(
                taskId.Value,
                PermissionNames.TaskView))
        {
            return NotFound();
        }

        var deleted = await _attachments.DeleteAsync(id, UserId);

        if (!deleted)
            return NotFound();

        return Ok(new
        {
            message = "Attachment deleted successfully."
        });
    }
}
