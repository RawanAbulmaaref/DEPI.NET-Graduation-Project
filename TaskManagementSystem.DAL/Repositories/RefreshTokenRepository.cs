using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Repositories;

public class RefreshTokenRepository : GenericRepository<RefreshToken>, IRefreshTokenRepository
{
    public RefreshTokenRepository(AppDbContext context) : base(context) { }

    public async Task<RefreshToken?> GetByTokenHashAsync(string tokenHash)
        => await _set.Include(t => t.User).FirstOrDefaultAsync(t => t.TokenHash == tokenHash);

    public async Task<IReadOnlyList<RefreshToken>> GetActiveByUserAsync(string userId, DateTime nowUtc)
        => await _set.AsNoTracking()
            .Where(t => t.UserId == userId && t.RevokedAt == null && t.ExpiresAt > nowUtc)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();

    public async Task<int> RevokeAllByUserAsync(string userId, DateTime nowUtc)
        => await _set
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, nowUtc));

    public async Task<int> DeleteExpiredAsync(DateTime nowUtc)
        => await _set.Where(t => t.ExpiresAt < nowUtc).ExecuteDeleteAsync();
}
