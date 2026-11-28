using Identity.Domain.Identity;

namespace Identity.Application.Abstractions;

public enum PasswordCheckResult
{
    Failed = 0,
    Success = 1,
    SuccessRehashNeeded = 2
}
