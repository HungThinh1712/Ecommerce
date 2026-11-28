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

public sealed class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, TokenPairResponse>
{
    private readonly IRefreshTokenRepository _tokens;
    private readonly IUserRepository _users;
    private readonly IJwtTokenFactory _jwt;
    private readonly IAuthSettings _settings;
    private readonly IClientInfo _client;
    private readonly IClock _clock;

    public RefreshTokenCommandHandler(IRefreshTokenRepository tokens, IUserRepository users, IJwtTokenFactory jwt, IAuthSettings settings, IClientInfo client, IClock clock)
    {
        _tokens = tokens;
        _users = users;
        _jwt = jwt;
        _settings = settings;
        _client = client;
        _clock = clock;
    }

    public async Task<TokenPairResponse> Handle(RefreshTokenCommand command, CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;
        var hash = RefreshToken.Hash(command.RefreshToken);
        var existing = await _tokens.LockByHashAsync(hash, cancellationToken);
        if (existing is null || existing.IsExpired(now))
            throw AppException.Unauthorized("Refresh token is invalid.");

        if (existing.WasRotated)
        {
            var family = await _tokens.LockFamilyAsync(existing.FamilyId, cancellationToken);
            foreach (var token in family)
                token.Revoke(now, _client.IpAddress, "reuse_detected");

            throw new CommitAndThrowException(AppException.Unauthorized("Refresh token reuse detected. Sign in again."));
        }

        if (existing.RevokedAt is not null)
            throw AppException.Unauthorized("Refresh token is invalid.");

        var user = await _users.GetByIdAsync(existing.UserId, cancellationToken) ?? throw AppException.Unauthorized("Refresh token is invalid.");
        try
        {
            user.EnsureCanAuthenticate(now);
        }
        catch (DomainException)
        {
            throw AppException.Unauthorized("Account cannot sign in.");
        }

        var raw = RefreshToken.GenerateRawToken();
        var newHash = RefreshToken.Hash(raw);
        existing.Revoke(now, _client.IpAddress, "rotated", newHash);
        var created = RefreshToken.Issue(user.Id, newHash, existing.FamilyId, now, now.AddDays(_settings.RefreshTokenDays), _client.IpAddress);
        await _tokens.AddAsync(created, cancellationToken);
        var access = _jwt.Create(user);
        return new TokenPairResponse(access.Token, access.ExpiresAt, raw, created.ExpiresAt);
    }
}
