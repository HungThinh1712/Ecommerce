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

public sealed class LogoutCommandHandler : IRequestHandler<LogoutCommand, bool>
{
    private readonly IRefreshTokenRepository _tokens;
    private readonly ICurrentUser _currentUser;
    private readonly IClientInfo _client;
    private readonly IClock _clock;

    public LogoutCommandHandler(IRefreshTokenRepository tokens, ICurrentUser currentUser, IClientInfo client, IClock clock)
    {
        _tokens = tokens;
        _currentUser = currentUser;
        _client = client;
        _clock = clock;
    }

    public async Task<bool> Handle(LogoutCommand command, CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;
        if (command.AllDevices)
        {
            if (_currentUser.UserId is null)
                throw AppException.Unauthorized("Sign in before logging out of all devices.");

            var active = await _tokens.LockActiveByUserAsync(_currentUser.UserId.Value, cancellationToken);
            foreach (var token in active)
                token.Revoke(now, _client.IpAddress, "logout_all");

            return true;
        }

        var existing = await _tokens.LockByHashAsync(RefreshToken.Hash(command.RefreshToken!), cancellationToken);
        if (existing is null)
            return true;

        if (_currentUser.UserId is not null && existing.UserId != _currentUser.UserId)
            throw AppException.Forbidden("Refresh token does not belong to the current user.");

        existing.Revoke(now, _client.IpAddress, "logout");
        return true;
    }
}
