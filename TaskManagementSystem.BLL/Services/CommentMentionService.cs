
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Services;

public class CommentMentionService : ICommentMentionService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICommentMentionRepository _mentionRepository;

    public CommentMentionService(
        IUnitOfWork unitOfWork,
        ICommentMentionRepository mentionRepository)
    {
        _unitOfWork = unitOfWork;
        _mentionRepository = mentionRepository;
    }

    public async Task<IReadOnlyList<CommentMention>> GetByCommentAsync(
        int commentId)
    {
        if (commentId <= 0)
            throw new ArgumentException("Invalid comment ID.");

        return await _mentionRepository.GetByCommentAsync(commentId);
    }

    public async Task<IReadOnlyList<CommentMention>> GetByUserAsync(
        string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("User ID is required.");

        return await _mentionRepository.GetByUserAsync(userId);
    }

    public async Task AddMentionAsync(int commentId, string userId)
    {
        if (commentId <= 0)
            throw new ArgumentException("Invalid comment ID.");

        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("User ID is required.");

        var repository = _unitOfWork.Repository<CommentMention>();

        var exists = await repository.AnyAsync(
            x => x.CommentId == commentId && x.UserId == userId);

        if (exists)
            return;

        await repository.AddAsync(new CommentMention
        {
            CommentId = commentId,
            UserId = userId.Trim()
        });

        await _unitOfWork.SaveChangesAsync();
    }

    public async Task<bool> RemoveMentionAsync(
        int commentId,
        string userId)
    {
        if (commentId <= 0)
            throw new ArgumentException("Invalid comment ID.");

        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("User ID is required.");

        var repository = _unitOfWork.Repository<CommentMention>();

        var mention = await repository.FirstOrDefaultAsync(
            x => x.CommentId == commentId && x.UserId == userId);

        if (mention is null)
            return false;

        repository.Remove(mention);

        await _unitOfWork.SaveChangesAsync();

        return true;
    }
}
