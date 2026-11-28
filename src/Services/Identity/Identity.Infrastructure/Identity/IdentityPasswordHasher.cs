using Identity.Application.Abstractions;
using Microsoft.AspNetCore.Identity;

namespace Identity.Infrastructure.Identity;

public sealed class IdentityPasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<object> _hasher = new();
    private readonly string _dummyHash;

    public IdentityPasswordHasher() => _dummyHash = _hasher.HashPassword(new object(), "unused-password-value");

    public string Hash(string password) => _hasher.HashPassword(new object(), password);

    public PasswordCheckResult Verify(string hash, string password) =>
        Map(_hasher.VerifyHashedPassword(new object(), hash, password));

    public void VerifyUnused(string password) => _hasher.VerifyHashedPassword(new object(), _dummyHash, password);

    private static PasswordCheckResult Map(PasswordVerificationResult result) => result switch
    {
        PasswordVerificationResult.Success => PasswordCheckResult.Success,
        PasswordVerificationResult.SuccessRehashNeeded => PasswordCheckResult.SuccessRehashNeeded,
        _ => PasswordCheckResult.Failed
    };
}
