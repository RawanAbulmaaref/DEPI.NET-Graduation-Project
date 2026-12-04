
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface IAttachmentRepository : IGenericRepository<Attachment>
{
    Task<IReadOnlyList<Attachment>> GetByTaskAsync(int taskId);

    Task<IReadOnlyList<Attachment>> GetByCommentAsync(int commentId);
}
