
using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class CommentRepository : GenericRepository<Comment>, ICommentRepository
{
    public CommentRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<Comment>> GetByTaskAsync(int taskId)
        => await _set
            .AsNoTracking()
            .Where(c => c.TaskId == taskId && c.ParentCommentId == null)
            .Include(c => c.Author)
            .Include(c => c.Replies)
                .ThenInclude(r => r.Author)
            .OrderBy(c => c.PostedAt)
            .ToListAsync();

    public async Task<Comment?> GetWithRepliesAsync(int commentId)
        => await _set
            .Include(c => c.Author)
            .Include(c => c.Replies)
                .ThenInclude(r => r.Author)
            .FirstOrDefaultAsync(c => c.Id == commentId);

    public async Task<bool> BelongsToTaskAsync(int commentId, int taskId)
    {
        return await _set.AnyAsync(c =>
            c.Id == commentId &&
            c.TaskId == taskId);
    }
}
