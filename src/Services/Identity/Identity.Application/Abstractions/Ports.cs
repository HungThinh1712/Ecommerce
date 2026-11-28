using Identity.Domain.Identity;

namespace Identity.Application.Abstractions;

public interface IJwtTokenFactory
{
    AccessToken Create(User user);
}

public interface IPasswordHasher
{
    string Hash(string password);
    PasswordCheckResult Verify(string hash, string password);
    void VerifyUnused(string password);
}

public interface IAuthSettings
{
    int AccessTokenMinutes { get; }
    int RefreshTokenDays { get; }
}

public interface IClientInfo
{
    string? IpAddress { get; }
}

public interface ICurrentUser
{
    Guid? UserId { get; }
}

public interface IUserRepository
{
    Task AddAsync(User user, CancellationToken cancellationToken);
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken);
}

public interface IRefreshTokenRepository
{
    Task AddAsync(RefreshToken token, CancellationToken cancellationToken);
    Task<RefreshToken?> LockByHashAsync(string tokenHash, CancellationToken cancellationToken);
    Task<IReadOnlyList<RefreshToken>> LockFamilyAsync(Guid familyId, CancellationToken cancellationToken);
    Task<IReadOnlyList<RefreshToken>> LockActiveByUserAsync(Guid userId, CancellationToken cancellationToken);
}

public interface ITransactionRunner
{
    Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken);
}

public interface IClock
{
    DateTime UtcNow { get; }
}

public enum PasswordCheckResult
{
    Failed = 0,
    Success = 1,
    SuccessRehashNeeded = 2
}

public sealed record AccessToken(string Token, DateTime ExpiresAt);
