using Identity.Domain.Identity;

namespace Identity.Application.Abstractions;

public interface IAuthSettings
{
    int AccessTokenMinutes { get; }
    int RefreshTokenDays { get; }
}
