using TaskManagementSystem.Domain.Entities;

namespace TaskMangementSystem.PL.ViewModels;

public class ActivityLogViewModel
{
    public IReadOnlyList<ActivityLogEntry> Activities { get; set; }
        = Array.Empty<ActivityLogEntry>();

    public DateTime? LastUpdated =>
        Activities.FirstOrDefault()?.Timestamp;
}
