using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Catalog.Application.Abstractions;
using Catalog.Domain.Identity;
using Catalog.Infrastructure.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Catalog.Api.Security;

public sealed class JwtTokenFactory : IJwtTokenFactory
{
    private readonly JwtOptions _options;
    private readonly IClock _clock;

    public JwtTokenFactory(IOptions<JwtOptions> options, IClock clock)
    {
        _options = options.Value;
        _clock = clock;
    }

    public AccessToken Create(User user)
    {
        var now = _clock.UtcNow;
        var expires = now.AddMinutes(_options.AccessTokenMinutes);
        var claims = new List<Claim>
        {
            new("sub", user.Id.ToString()),
            new("email", user.Email.Value),
            new("jti", Guid.NewGuid().ToString("N"))
        };

        claims.AddRange(user.GetRoles().Select(role => new Claim("role", role.ToString())));
        claims.AddRange(user.Permissions().Select(permission => new Claim("permission", permission)));

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey)), SecurityAlgorithms.HmacSha256));

        return new AccessToken(new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}

public sealed class HttpCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _accessor;

    public HttpCurrentUser(IHttpContextAccessor accessor) => _accessor = accessor;

    public Guid? UserId
    {
        get
        {
            var value = _accessor.HttpContext?.User.FindFirst("sub")?.Value;
            return Guid.TryParse(value, out var id) ? id : null;
        }
    }

    public bool CanViewUnpublished =>
        _accessor.HttpContext?.User.Claims.Any(claim =>
            claim.Type == "role" && claim.Value is "Admin" or "ProductManager" or "InventoryManager" or "Viewer") == true;

    public bool HasPermission(string permission) =>
        _accessor.HttpContext?.User.HasClaim("permission", permission) == true;
}

public sealed class HttpClientInfo : IClientInfo
{
    private readonly IHttpContextAccessor _accessor;

    public HttpClientInfo(IHttpContextAccessor accessor) => _accessor = accessor;

    public string? IpAddress => _accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
}
