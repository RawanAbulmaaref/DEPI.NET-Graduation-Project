using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface IInvitationRepository : IGenericRepository<Invitation>
{
    // Includes Team, Role and SentBy
    Task<Invitation?> GetWithDetailsAsync(int invitationId);

    Task<IReadOnlyList<Invitation>> GetByTeamAsync(int teamId);
    Task<IReadOnlyList<Invitation>> GetPendingByTeamAsync(int teamId);
    Task<IReadOnlyList<Invitation>> GetPendingByEmailAsync(string email);

    // Prevents sending a duplicate invitation to the same email for the same team
    Task<bool> HasPendingInvitationAsync(int teamId, string email);

    // Pending invitations whose ExpiresAt has passed (for a cleanup / expiry job)
    Task<IReadOnlyList<Invitation>> GetExpiredPendingAsync(DateTime nowUtc);
}
