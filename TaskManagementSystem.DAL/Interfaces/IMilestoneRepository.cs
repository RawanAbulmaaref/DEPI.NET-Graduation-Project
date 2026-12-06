using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface IMilestoneRepository : IGenericRepository<Milestone>
{
    Task<IReadOnlyList<Milestone>> GetByProjectAsync(int projectId);
    Task<IReadOnlyList<Milestone>> GetByStatusAsync(int projectId, string status);

    // Milestones dated today or later, soonest first
    Task<IReadOnlyList<Milestone>> GetUpcomingAsync(int projectId, DateOnly fromDate, int take = 5);

    // Milestones dated before today whose Status is not the given "done" status (e.g. "Completed")
    Task<IReadOnlyList<Milestone>> GetOverdueAsync(int projectId, DateOnly today, string doneStatus);

    Task<bool> NameExistsInProjectAsync(int projectId, string name, int? excludeMilestoneId = null);
}
