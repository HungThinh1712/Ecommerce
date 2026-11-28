using System.Security.Cryptography;
using System.Text;
using Identity.Domain.Common;
using Identity.Domain.Constants;

namespace Identity.Domain.Identity;

public sealed class RefreshToken : AggregateRoot
{
    private RefreshToken()
    {
    }

    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = null!;
    public Guid FamilyId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public string? ReplacedByTokenHash { get; private set; }
    public string? CreatedByIp { get; private set; }
    public string? RevokedByIp { get; private set; }
    public string? RevocationReason { get; private set; }

    public bool IsExpired(DateTime utcNow) => utcNow >= ExpiresAt;

    public bool IsActive(DateTime utcNow) => RevokedAt is null && !IsExpired(utcNow);

    public bool WasRotated => RevokedAt is not null && ReplacedByTokenHash is not null;

    public static RefreshToken Issue(Guid userId, string tokenHash, Guid familyId, DateTime utcNow, DateTime expiresAt, string? createdByIp)
    {
        if (userId == Guid.Empty)
            throw new DomainException(IdentityErrors.RefreshUser, "Refresh token user is required.");

        if (string.IsNullOrWhiteSpace(tokenHash))
            throw new DomainException(IdentityErrors.RefreshHash, "Refresh token hash is required.");

        if (expiresAt <= utcNow)
            throw new DomainException(IdentityErrors.RefreshExpiry, "Refresh token expiry must be in the future.");

        return new RefreshToken
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            TokenHash = tokenHash,
            FamilyId = familyId == Guid.Empty ? Guid.CreateVersion7() : familyId,
            CreatedAt = utcNow,
            ExpiresAt = expiresAt,
            CreatedByIp = createdByIp
        };
    }

    public void Revoke(DateTime utcNow, string? revokedByIp, string reason, string? replacedByTokenHash = null)
    {
        if (RevokedAt is not null)
            return;

        RevokedAt = utcNow;
        RevokedByIp = revokedByIp;
        RevocationReason = reason;
        ReplacedByTokenHash = replacedByTokenHash;
    }

    public static string GenerateRawToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

    public static string Hash(string rawToken)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
            throw new DomainException(IdentityErrors.RefreshRaw, "Refresh token is required.");

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
    }
}
