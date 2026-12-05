using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface ICommentRepository : IGenericRepository<Comment>
{
    Task<IReadOnlyList<Comment>> GetByTaskAsync(int taskId);

    Task<Comment?> GetWithRepliesAsync(int commentId);

    Task<bool> BelongsToTaskAsync(int commentId, int taskId);
}