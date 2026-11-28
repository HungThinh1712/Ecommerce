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

public sealed class RevokeTokenCommandHandler : IRequestHandler<RevokeTokenCommand, bool>
{
    private readonly IRefreshTokenRepository _tokens;
    private readonly IClientInfo _client;
    private readonly IClock _clock;

    public RevokeTokenCommandHandler(IRefreshTokenRepository tokens, IClientInfo client, IClock clock)
    {
        _tokens = tokens;
        _client = client;
        _clock = clock;
    }

    public async Task<bool> Handle(RevokeTokenCommand command, CancellationToken cancellationToken)
    {
        var existing = await _tokens.LockByHashAsync(RefreshToken.Hash(command.RefreshToken), cancellationToken);
        existing?.Revoke(_clock.UtcNow, _client.IpAddress, "revoked");
        return true;
    }
}
