
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Interfaces;

public interface ICommentMentionService
{
    Task<IReadOnlyList<CommentMention>> GetByCommentAsync(int commentId);

    Task<IReadOnlyList<CommentMention>> GetByUserAsync(string userId);

    Task AddMentionAsync(int commentId, string userId);

    Task<bool> RemoveMentionAsync(int commentId, string userId);
}
