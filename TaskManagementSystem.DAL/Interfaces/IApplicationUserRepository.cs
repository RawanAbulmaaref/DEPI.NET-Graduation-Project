using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

// Read/query side only. Create, password and role operations should go through UserManager.
public interface IApplicationUserRepository : IGenericRepository<ApplicationUser>
{
    Task<ApplicationUser?> GetByEmailAsync(string email);
    Task<bool> EmailExistsAsync(string email);
    Task<ApplicationUser?> GetWithTeamMembershipsAsync(string userId);
    Task<ApplicationUser?> GetWithOwnedWorkspacesAsync(string userId);
    Task<IReadOnlyList<ApplicationUser>> GetByIdsAsync(IEnumerable<string> userIds);
    Task<IReadOnlyList<ApplicationUser>> SearchAsync(string term, int take = 10);
    Task<IReadOnlyList<ApplicationUser>> GetByAccountStatusAsync(string accountStatus);
}
