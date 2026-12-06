
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class CommentService : ICommentService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICommentRepository _commentRepository;
    private readonly ICommentMentionRepository _mentionRepository;
    private readonly ITaskItemRepository _taskRepository;
    private readonly IActivityLogEntryService _activityLogService;
    private readonly INotificationService _notificationService;
    private readonly UserManager<ApplicationUser> _userManager;

    public CommentService(
        IUnitOfWork unitOfWork,
        ICommentRepository commentRepository,
        ICommentMentionRepository mentionRepository,
        ITaskItemRepository taskRepository,
        IActivityLogEntryService activityLogService,
        INotificationService notificationService,
        UserManager<ApplicationUser> userManager)
    {
        _unitOfWork = unitOfWork;
        _commentRepository = commentRepository;
        _mentionRepository = mentionRepository;
        _taskRepository = taskRepository;
        _activityLogService = activityLogService;
        _notificationService = notificationService;
        _userManager = userManager;
    }

    public async Task<IReadOnlyList<Comment>> GetByTaskAsync(int taskId)
    {
        if (taskId <= 0)
            throw new ArgumentException("Invalid task ID.", nameof(taskId));

        return await _commentRepository.GetByTaskAsync(taskId);
    }

    public async Task<Comment?> GetWithRepliesAsync(int commentId)
    {
        if (commentId <= 0)
            throw new ArgumentException("Invalid comment ID.", nameof(commentId));

        return await _commentRepository.GetWithRepliesAsync(commentId);
    }

    public async Task<Comment> CreateAsync(Comment comment)
    {
        ArgumentNullException.ThrowIfNull(comment);

        if (comment.TaskId <= 0)
            throw new ArgumentException("A valid task ID is required.");

        if (comment.ParentCommentId.HasValue)
        {
            var parentExists = await _commentRepository.BelongsToTaskAsync(
                comment.ParentCommentId.Value,
                comment.TaskId);

            if (!parentExists)
                throw new ArgumentException(
                    "Parent comment does not exist or belongs to another task.");
        }

        if (string.IsNullOrWhiteSpace(comment.AuthorId))
            throw new ArgumentException("Author ID is required.");

        if (string.IsNullOrWhiteSpace(comment.Content))
            throw new ArgumentException("Comment content cannot be empty.");

        var task = await _taskRepository.GetDetailsAsync(comment.TaskId);

        comment.Content = comment.Content.Trim();
        comment.PostedAt = DateTime.UtcNow;

        await _unitOfWork.Repository<Comment>().AddAsync(comment);
        await _unitOfWork.SaveChangesAsync();

        await SyncMentionsAsync(comment.Id, comment.Content);

        await _activityLogService.CreateAsync(new ActivityLogEntry
        {
            UserId = comment.AuthorId,
            TaskId = comment.TaskId,
            ProjectId = task?.Column?.Board?.ProjectId,
            ActionType = "Comment Created",
            Description = "A new comment was added to a task.",
            EntityName = "Comment",
            EntityId = comment.Id
        });

        return comment;
    }

    public async Task<bool> UpdateAsync(int commentId, string content)
    {
        if (commentId <= 0)
            throw new ArgumentException("Invalid comment ID.", nameof(commentId));

        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("Comment content cannot be empty.");

        var repository = _unitOfWork.Repository<Comment>();
        var comment = await repository.GetByIdAsync(commentId);

        if (comment is null)
            return false;

        var task = await _taskRepository.GetDetailsAsync(comment.TaskId);

        comment.Content = content.Trim();
        comment.EditedAt = DateTime.UtcNow;

        repository.Update(comment);
        await _unitOfWork.SaveChangesAsync();

        await SyncMentionsAsync(comment.Id, comment.Content);

        await _activityLogService.CreateAsync(new ActivityLogEntry
        {
            UserId = comment.AuthorId,
            TaskId = comment.TaskId,
            ProjectId = task?.Column?.Board?.ProjectId,
            ActionType = "Comment Updated",
            Description = "A comment was updated.",
            EntityName = "Comment",
            EntityId = comment.Id
        });

        return true;
    }

    public async Task<bool> DeleteAsync(int commentId)
    {
        if (commentId <= 0)
            throw new ArgumentException("Invalid comment ID.", nameof(commentId));

        var repository = _unitOfWork.Repository<Comment>();
        var comment = await repository.GetByIdAsync(commentId);

        if (comment is null)
            return false;

        var task = await _taskRepository.GetDetailsAsync(comment.TaskId);

        var activity = new ActivityLogEntry
        {
            UserId = comment.AuthorId,
            TaskId = comment.TaskId,
            ProjectId = task?.Column?.Board?.ProjectId,
            ActionType = "Comment Deleted",
            Description = "A comment was deleted.",
            EntityName = "Comment",
            EntityId = comment.Id
        };

        repository.Remove(comment);
        await _unitOfWork.SaveChangesAsync();

        await _activityLogService.CreateAsync(activity);

        return true;
    }

    private async Task SyncMentionsAsync(int commentId, string content)
    {
        var matches = Regex.Matches(
            content,
            @"(?<![\w])@([A-Za-z0-9._-]+)");

        var usernames = matches
            .Select(match => match.Groups[1].Value)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var mentionedUsers = new Dictionary<string, ApplicationUser>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var username in usernames)
        {
            var user = await _userManager.FindByNameAsync(username);

            if (user != null)
                mentionedUsers[user.Id] = user;
        }

        var existingMentions =
            await _mentionRepository.GetByCommentAsync(commentId);

        var mentionRepository =
            _unitOfWork.Repository<CommentMention>();

        var newMentionedUserIds = new HashSet<string>(
            mentionedUsers.Keys,
            StringComparer.OrdinalIgnoreCase);

        foreach (var existing in existingMentions)
        {
            if (!newMentionedUserIds.Contains(existing.UserId))
            {
                mentionRepository.Remove(existing);
            }
            else
            {
                newMentionedUserIds.Remove(existing.UserId);
            }
        }

        foreach (var userId in newMentionedUserIds)
        {
            await mentionRepository.AddAsync(new CommentMention
            {
                CommentId = commentId,
                UserId = userId
            });
        }

        await _unitOfWork.SaveChangesAsync();

        if (newMentionedUserIds.Count == 0)
            return;

        var comment = await _commentRepository.GetWithRepliesAsync(commentId);

        if (comment is null)
            return;

        var author = await _userManager.FindByIdAsync(comment.AuthorId);

        var authorName = author is null
            ? "Someone"
            : $"{author.FirstName} {author.LastName}".Trim();

        foreach (var userId in newMentionedUserIds)
        {
            // Do not notify the user who mentioned themselves.
            if (userId == comment.AuthorId)
                continue;

            await _notificationService.CreateAsync(new Notification
            {
                UserId = userId,
                TaskId = comment.TaskId,
                CommentId = comment.Id,
                Type = "Mention",
                MessageText = $"{authorName} mentioned you in a comment."
            });
        }
    }
}

