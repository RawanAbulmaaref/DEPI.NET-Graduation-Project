using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class MilestoneRepository : GenericRepository<Milestone>, IMilestoneRepository
{
    public MilestoneRepository(AppDbContext context) : base(context) { }

    public async Task<IReadOnlyList<Milestone>> GetByProjectAsync(int projectId)
        => await _set.AsNoTracking()
            .Where(m => m.ProjectId == projectId)
            .OrderBy(m => m.MilestoneDate)
            .ToListAsync();

    public async Task<IReadOnlyList<Milestone>> GetByStatusAsync(int projectId, string status)
        => await _set.AsNoTracking()
            .Where(m => m.ProjectId == projectId && m.Status == status)
            .OrderBy(m => m.MilestoneDate)
            .ToListAsync();

    public async Task<IReadOnlyList<Milestone>> GetUpcomingAsync(int projectId, DateOnly fromDate, int take = 5)
        => await _set.AsNoTracking()
            .Where(m => m.ProjectId == projectId && m.MilestoneDate >= fromDate)
            .OrderBy(m => m.MilestoneDate)
            .Take(take)
            .ToListAsync();

    public async Task<IReadOnlyList<Milestone>> GetOverdueAsync(int projectId, DateOnly today, string doneStatus)
        => await _set.AsNoTracking()
            .Where(m => m.ProjectId == projectId && m.MilestoneDate < today && m.Status != doneStatus)
            .OrderBy(m => m.MilestoneDate)
            .ToListAsync();

    public async Task<bool> NameExistsInProjectAsync(int projectId, string name, int? excludeMilestoneId = null)
        => await _set.AnyAsync(m => m.ProjectId == projectId
                                      && m.Name == name
                                      && (excludeMilestoneId == null || m.Id != excludeMilestoneId));
}
