using Identity.Application.Abstractions;
using Microsoft.AspNetCore.Identity;

namespace Identity.Infrastructure.Identity;

public sealed class JwtOptions : IAuthSettings
{
    public const string Section = "Jwt";
    public string Issuer { get; set; } = "ecommerce-identity";
    public string Audience { get; set; } = "ecommerce-clients";
    public string SigningKey { get; set; } = "";
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;
}
