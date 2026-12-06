
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Seed;
using TaskManagementSystem.Domain.Entities;
using TaskMangementSystem.PL.ViewModels;

namespace TaskMangementSystem.PL.Controllers;

[Authorize]
public class CommentController : Controller
{
    private readonly ICommentService _comments;
    private readonly ITaskItemRepository _tasks;
    private readonly IPermissionChecker _permissions;
    private readonly ICurrentUserService _user;

    public CommentController(
        ICommentService comments,
        ITaskItemRepository tasks,
        IPermissionChecker permissions,
        ICurrentUserService user)
    {
        _comments = comments;
        _tasks = tasks;
        _permissions = permissions;
        _user = user;
    }

    private string UserId => _user.UserId!;

    private async Task<bool> CanAccessTaskAsync(int taskId, string permission)
    {
        var task = await _tasks.GetDetailsAsync(taskId);

        if (task == null)
            return false;

        return await _permissions.HasPermissionAsync(
            UserId,
            permission,
            workspaceId: task.Column.Board.Project.WorkspaceId);
    }

    public async Task<IActionResult> Index(int taskId)
    {
        if (!await CanAccessTaskAsync(taskId, PermissionNames.TaskView))
            return NotFound();

        var comments = await _comments.GetByTaskAsync(taskId);

        var model = new CommentsViewModel
        {
            TaskId = taskId,
            CurrentUserId = UserId,
            Comments = comments
        };

        ViewData["Title"] = "Comments";
        ViewData["Section"] = "Collaboration";

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        int taskId,
        string content,
        int? parentCommentId)
    {
        if (!await CanAccessTaskAsync(taskId, PermissionNames.CommentCreate))
            return Forbid();

        if (string.IsNullOrWhiteSpace(content))
        {
            TempData["Error"] = "Comment cannot be empty.";
            return RedirectToAction(nameof(Index), new { taskId });
        }

        try
        {
            await _comments.CreateAsync(new Comment
            {
                TaskId = taskId,
                AuthorId = UserId,
                Content = content,
                ParentCommentId = parentCommentId
            });

            TempData["Success"] = "Comment added successfully.";
        }
        catch (ArgumentException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index), new { taskId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int commentId, string content)
    {
        var comment = await _comments.GetWithRepliesAsync(commentId);

        if (comment == null)
            return NotFound();

        if (comment.AuthorId != UserId)
            return Forbid();

        if (!await CanAccessTaskAsync(comment.TaskId, PermissionNames.TaskView))
            return NotFound();

        if (string.IsNullOrWhiteSpace(content))
        {
            TempData["Error"] = "Comment cannot be empty.";
            return RedirectToAction(nameof(Index), new { taskId = comment.TaskId });
        }

        var updated = await _comments.UpdateAsync(commentId, content);

        TempData[updated ? "Success" : "Error"] =
            updated ? "Comment updated successfully." : "Comment was not found.";

        return RedirectToAction(nameof(Index), new { taskId = comment.TaskId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int commentId)
    {
        var comment = await _comments.GetWithRepliesAsync(commentId);

        if (comment == null)
            return NotFound();

        if (comment.AuthorId != UserId)
            return Forbid();

        if (!await CanAccessTaskAsync(comment.TaskId, PermissionNames.TaskView))
            return NotFound();

        if (comment.Replies.Any())
        {
            TempData["Error"] =
                "Cannot delete this comment because it has replies.";

            return RedirectToAction(nameof(Index), new { taskId = comment.TaskId });
        }

        var deleted = await _comments.DeleteAsync(commentId);

        TempData[deleted ? "Success" : "Error"] =
            deleted ? "Comment deleted successfully." : "Comment was not found.";

        return RedirectToAction(nameof(Index), new { taskId = comment.TaskId });
    }
}
