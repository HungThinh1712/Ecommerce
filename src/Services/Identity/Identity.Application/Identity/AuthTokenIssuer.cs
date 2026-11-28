using Identity.Application.Abstractions;
using Identity.Application.Behaviors;
using Identity.Application.Common;
using Identity.Domain.Enums;
using Identity.Domain.Common;
using Identity.Domain.Identity;
using Identity.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Identity.Application.Identity;

internal static class AuthTokenIssuer
{
    public static async Task<TokenPairResponse> IssueAsync(
        User user,
        IJwtTokenFactory jwt,
        IRefreshTokenRepository tokens,
        IAuthSettings settings,
        IClientInfo client,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        var raw = RefreshToken.GenerateRawToken();
        var refresh = RefreshToken.Issue(user.Id, RefreshToken.Hash(raw), Guid.CreateVersion7(), utcNow, utcNow.AddDays(settings.RefreshTokenDays), client.IpAddress);
        await tokens.AddAsync(refresh, cancellationToken);
        var access = jwt.Create(user);
        return new TokenPairResponse(access.Token, access.ExpiresAt, raw, refresh.ExpiresAt);
    }
}
