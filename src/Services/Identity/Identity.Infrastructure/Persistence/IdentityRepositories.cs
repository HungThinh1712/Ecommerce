using System.Data;
using Identity.Application.Abstractions;
using Identity.Domain.Identity;
using Identity.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Identity.Infrastructure.Persistence;

public sealed class UserRepository : IUserRepository
{
    private readonly IdentityDbContext _db;

    public UserRepository(IdentityDbContext db) => _db = db;

    public Task AddAsync(User user, CancellationToken cancellationToken) =>
        _db.Users.AddAsync(user, cancellationToken).AsTask();

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _db.Users.Include(user => user.RoleAssignments).FirstOrDefaultAsync(user => user.Id == id, cancellationToken);

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken)
    {
        var address = new EmailAddress(email);
        return _db.Users.Include(user => user.RoleAssignments).FirstOrDefaultAsync(user => user.Email == address, cancellationToken);
    }
}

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

internal static class MySqlRowLock
{
    public static async Task AcquireAsync(IdentityDbContext db, string sql, CancellationToken cancellationToken, object parameter)
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Row locks require an active database transaction.");

        var connection = db.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.Transaction = db.Database.CurrentTransaction.GetDbTransaction();
        command.CommandText = sql;
        var dbParameter = command.CreateParameter();
        dbParameter.ParameterName = "@p0";
        dbParameter.Value = parameter;
        command.Parameters.Add(dbParameter);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
        }
    }
}
