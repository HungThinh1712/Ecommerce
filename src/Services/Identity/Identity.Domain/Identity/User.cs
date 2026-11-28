using Identity.Domain.Common;
using Identity.Domain.Enums;
using Identity.Domain.Security;
using Identity.Domain.ValueObjects;

namespace Identity.Domain.Identity;

public sealed class User : AggregateRoot
{
    public const int MaxDisplayNameLength = 100;
    public const int LockoutThreshold = 5;

    private readonly List<AssignedRole> _roles = [];

    private User()
    {
    }

    public EmailAddress Email { get; private set; }
    public string PasswordHash { get; private set; } = null!;
    public string DisplayName { get; private set; } = null!;
    public UserStatus Status { get; private set; }
    public int FailedAccessCount { get; private set; }
    public DateTime? LockoutEnd { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public IReadOnlyCollection<AssignedRole> RoleAssignments => _roles;

    public IReadOnlyCollection<UserRole> GetRoles() => _roles.Select(role => role.Role).ToArray();

    public static User Register(EmailAddress email, string passwordHash, string displayName, UserRole role, DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new DomainException("user.password", "Password hash is required.");

        var user = new User
        {
            Id = Guid.CreateVersion7(),
            Email = email,
            PasswordHash = passwordHash,
            DisplayName = RequireDisplayName(displayName),
            Status = UserStatus.Active,
            CreatedAt = utcNow
        };
        user._roles.Add(new AssignedRole(role));
        return user;
    }

    public void EnsureCanAuthenticate(DateTime utcNow)
    {
        if (Status != UserStatus.Active)
            throw new DomainException("user.disabled", "This account is disabled.");

        if (LockoutEnd is not null && LockoutEnd > utcNow)
            throw new DomainException("user.locked", "This account is temporarily locked.");
    }

    public void RecordFailedAccess(DateTime utcNow)
    {
        FailedAccessCount++;
        if (FailedAccessCount >= LockoutThreshold)
            LockoutEnd = utcNow.AddMinutes(15);

        UpdatedAt = utcNow;
    }

    public void RecordSuccessfulAccess(DateTime utcNow)
    {
        FailedAccessCount = 0;
        LockoutEnd = null;
        UpdatedAt = utcNow;
    }

    public void ReplacePasswordHash(string passwordHash, DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new DomainException("user.password", "Password hash is required.");

        PasswordHash = passwordHash;
        UpdatedAt = utcNow;
    }

    public IReadOnlyCollection<string> Permissions() => Security.Permissions.For(GetRoles());

    private static string RequireDisplayName(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
            throw new DomainException("user.display_name", "Display name is required.");

        var trimmed = displayName.Trim();
        if (trimmed.Length > MaxDisplayNameLength)
            throw new DomainException("user.display_name_length", "Display name cannot exceed 100 characters.");

        return trimmed;
    }
}

public sealed class AssignedRole
{
    private AssignedRole()
    {
    }

    public AssignedRole(UserRole role) => Role = role;

    public UserRole Role { get; private set; }
}
