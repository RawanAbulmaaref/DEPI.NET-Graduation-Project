using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface IRefreshTokenRepository : IGenericRepository<RefreshToken>
{
    // TokenHash is unique
    Task<RefreshToken?> GetByTokenHashAsync(string tokenHash);

    // Not revoked and not expired
    Task<IReadOnlyList<RefreshToken>> GetActiveByUserAsync(string userId, DateTime nowUtc);

    // These two run directly in the database (no SaveChangesAsync needed) and return affected rows
    Task<int> RevokeAllByUserAsync(string userId, DateTime nowUtc);
    Task<int> DeleteExpiredAsync(DateTime nowUtc);
}
