using System.Data;
using Identity.Application.Abstractions;
using Identity.Domain.Identity;
using Identity.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Identity.Infrastructure.Persistence;

public sealed class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly IdentityDbContext _db;

    public RefreshTokenRepository(IdentityDbContext db) => _db = db;

    public Task AddAsync(RefreshToken token, CancellationToken cancellationToken) =>
        _db.RefreshTokens.AddAsync(token, cancellationToken).AsTask();

    public async Task<RefreshToken?> LockByHashAsync(string tokenHash, CancellationToken cancellationToken)
    {
        await MySqlRowLock.AcquireAsync(_db, "SELECT Id FROM RefreshTokens WHERE TokenHash = @p0 FOR UPDATE", cancellationToken, tokenHash);
        return await _db.RefreshTokens.FirstOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);
    }

    public async Task<IReadOnlyList<RefreshToken>> LockFamilyAsync(Guid familyId, CancellationToken cancellationToken)
    {
        await MySqlRowLock.AcquireAsync(_db, "SELECT Id FROM RefreshTokens WHERE FamilyId = @p0 FOR UPDATE", cancellationToken, familyId);
        return await _db.RefreshTokens.Where(token => token.FamilyId == familyId).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RefreshToken>> LockActiveByUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        await MySqlRowLock.AcquireAsync(_db, "SELECT Id FROM RefreshTokens WHERE UserId = @p0 AND RevokedAt IS NULL FOR UPDATE", cancellationToken, userId);
        return await _db.RefreshTokens.Where(token => token.UserId == userId && token.RevokedAt == null).ToListAsync(cancellationToken);
    }
}
