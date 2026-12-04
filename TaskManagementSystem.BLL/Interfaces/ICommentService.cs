
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Interfaces;

public interface ICommentService
{
    Task<IReadOnlyList<Comment>> GetByTaskAsync(int taskId);

    Task<Comment?> GetWithRepliesAsync(int commentId);

    Task<Comment> CreateAsync(Comment comment);

    Task<bool> UpdateAsync(int commentId, string content);

    Task<bool> DeleteAsync(int commentId);
}
