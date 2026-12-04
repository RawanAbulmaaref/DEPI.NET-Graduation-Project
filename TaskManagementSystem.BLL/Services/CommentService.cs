
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Services;

public class CommentService : ICommentService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICommentRepository _commentRepository;

    public CommentService(
        IUnitOfWork unitOfWork,
        ICommentRepository commentRepository)
    {
        _unitOfWork = unitOfWork;
        _commentRepository = commentRepository;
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

        if (string.IsNullOrWhiteSpace(comment.AuthorId))
            throw new ArgumentException("Author ID is required.");

        if (string.IsNullOrWhiteSpace(comment.Content))
            throw new ArgumentException("Comment content cannot be empty.");

        comment.Content = comment.Content.Trim();
        comment.PostedAt = DateTime.UtcNow;

        await _unitOfWork.Repository<Comment>().AddAsync(comment);
        await _unitOfWork.SaveChangesAsync();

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

        comment.Content = content.Trim();
        comment.EditedAt = DateTime.UtcNow;

        repository.Update(comment);
        await _unitOfWork.SaveChangesAsync();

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

        repository.Remove(comment);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }
}
