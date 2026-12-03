using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class InvitationRepository : GenericRepository<Invitation>, IInvitationRepository
{
    private const string PendingStatus = "Pending"; // default value of Invitation.Status

    public InvitationRepository(AppDbContext context) : base(context) { }

    public async Task<Invitation?> GetWithDetailsAsync(int invitationId)
        => await _set
            .Include(i => i.Team)
            .Include(i => i.Role)
            .Include(i => i.SentBy)
            .FirstOrDefaultAsync(i => i.Id == invitationId);

    public async Task<IReadOnlyList<Invitation>> GetByTeamAsync(int teamId)
        => await _set.AsNoTracking()
            .Include(i => i.Role)
            .Where(i => i.TeamId == teamId)
            .OrderByDescending(i => i.SentAt)
            .ToListAsync();

    public async Task<IReadOnlyList<Invitation>> GetPendingByTeamAsync(int teamId)
        => await _set.AsNoTracking()
            .Include(i => i.Role)
            .Where(i => i.TeamId == teamId && i.Status == PendingStatus)
            .OrderByDescending(i => i.SentAt)
            .ToListAsync();

    public async Task<IReadOnlyList<Invitation>> GetPendingByEmailAsync(string email)
        => await _set.AsNoTracking()
            .Include(i => i.Team)
            .Include(i => i.Role)
            .Where(i => i.InviteeEmail == email && i.Status == PendingStatus)
            .OrderByDescending(i => i.SentAt)
            .ToListAsync();

    public async Task<bool> HasPendingInvitationAsync(int teamId, string email)
        => await _set.AnyAsync(i => i.TeamId == teamId
                                      && i.InviteeEmail == email
                                      && i.Status == PendingStatus);

    public async Task<IReadOnlyList<Invitation>> GetExpiredPendingAsync(DateTime nowUtc)
        => await _set
            .Where(i => i.Status == PendingStatus && i.ExpiresAt < nowUtc)
            .ToListAsync();
}
