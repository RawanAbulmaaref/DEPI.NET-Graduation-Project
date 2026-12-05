using TaskManagementSystem.Domain.Entities;

namespace TaskMangementSystem.PL.ViewModels;

public class CommentsViewModel
{
    public int TaskId { get; set; }

    public string CurrentUserId { get; set; } = string.Empty;

    public IReadOnlyList<Comment> Comments { get; set; }
        = Array.Empty<Comment>();
}