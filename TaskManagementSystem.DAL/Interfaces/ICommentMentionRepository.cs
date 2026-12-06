
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface ICommentMentionRepository : IGenericRepository<CommentMention>
{
    Task<IReadOnlyList<CommentMention>> GetByCommentAsync(int commentId);

    Task<IReadOnlyList<CommentMention>> GetByUserAsync(string userId);
}
