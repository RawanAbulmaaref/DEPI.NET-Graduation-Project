
using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class AttachmentRepository
    : GenericRepository<Attachment>, IAttachmentRepository
{
    public AttachmentRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<Attachment>> GetByTaskAsync(int taskId)
        => await _set
            .AsNoTracking()
            .Where(a => a.TaskId == taskId)
            .Include(a => a.UploadedBy)
            .OrderByDescending(a => a.UploadedAt)
            .ToListAsync();

    public async Task<IReadOnlyList<Attachment>> GetByCommentAsync(int commentId)
        => await _set
            .AsNoTracking()
            .Where(a => a.CommentId == commentId)
            .Include(a => a.UploadedBy)
            .OrderByDescending(a => a.UploadedAt)
            .ToListAsync();
}
