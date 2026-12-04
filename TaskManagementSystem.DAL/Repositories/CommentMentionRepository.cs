
using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class CommentMentionRepository
    : GenericRepository<CommentMention>, ICommentMentionRepository
{
    public CommentMentionRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<CommentMention>> GetByCommentAsync(int commentId)
        => await _set
            .AsNoTracking()
            .Where(cm => cm.CommentId == commentId)
            .Include(cm => cm.User)
            .ToListAsync();

    public async Task<IReadOnlyList<CommentMention>> GetByUserAsync(string userId)
        => await _set
            .AsNoTracking()
            .Where(cm => cm.UserId == userId)
            .Include(cm => cm.Comment)
            .OrderByDescending(cm => cm.Comment.PostedAt)
            .ToListAsync();
}
