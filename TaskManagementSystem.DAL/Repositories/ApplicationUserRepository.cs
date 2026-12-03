using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class ApplicationUserRepository : GenericRepository<ApplicationUser>, IApplicationUserRepository
{
    public ApplicationUserRepository(AppDbContext context) : base(context) { }

    public async Task<ApplicationUser?> GetByEmailAsync(string email)
        => await _set.FirstOrDefaultAsync(u => u.NormalizedEmail == email.ToUpperInvariant());

    public async Task<bool> EmailExistsAsync(string email)
        => await _set.AnyAsync(u => u.NormalizedEmail == email.ToUpperInvariant());

    public async Task<ApplicationUser?> GetWithTeamMembershipsAsync(string userId)
        => await _set.Include(u => u.TeamMemberships)
                       .FirstOrDefaultAsync(u => u.Id == userId);

    public async Task<ApplicationUser?> GetWithOwnedWorkspacesAsync(string userId)
        => await _set.Include(u => u.OwnedWorkspaces)
                       .FirstOrDefaultAsync(u => u.Id == userId);

    public async Task<IReadOnlyList<ApplicationUser>> GetByIdsAsync(IEnumerable<string> userIds)
    {
        var ids = userIds.Distinct().ToList();
        return await _set.AsNoTracking().Where(u => ids.Contains(u.Id)).ToListAsync();
    }

    public async Task<IReadOnlyList<ApplicationUser>> SearchAsync(string term, int take = 10)
        => await _set.AsNoTracking()
            .Where(u => u.FirstName.Contains(term) || u.LastName.Contains(term) ||
                        (u.Email != null && u.Email.Contains(term)))
            .OrderBy(u => u.FirstName).ThenBy(u => u.LastName)
            .Take(take)
            .ToListAsync();

    public async Task<IReadOnlyList<ApplicationUser>> GetByAccountStatusAsync(string accountStatus)
        => await _set.AsNoTracking().Where(u => u.AccountStatus == accountStatus).ToListAsync();
}
