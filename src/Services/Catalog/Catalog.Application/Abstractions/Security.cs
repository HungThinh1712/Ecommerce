using Catalog.Domain.Identity;

namespace Catalog.Application.Abstractions;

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
    bool CanViewUnpublished { get; }
    bool HasPermission(string permission);
}

public enum PasswordCheckResult
{
    Failed = 0,
    Success = 1,
    SuccessRehashNeeded = 2
}

public sealed record AccessToken(string Token, DateTime ExpiresAt);
