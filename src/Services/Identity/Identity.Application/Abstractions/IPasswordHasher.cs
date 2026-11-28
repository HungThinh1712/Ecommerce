using Identity.Domain.Identity;

namespace Identity.Application.Abstractions;

public interface IPasswordHasher
{
    string Hash(string password);
    PasswordCheckResult Verify(string hash, string password);
    void VerifyUnused(string password);
}
