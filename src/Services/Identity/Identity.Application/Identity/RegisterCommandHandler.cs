using Identity.Application.Abstractions;
using Identity.Application.Behaviors;
using Identity.Application.Common;
using Identity.Domain.Enums;
using Identity.Domain.Common;
using Identity.Domain.Identity;
using Identity.Domain.ValueObjects;
using FluentValidation;
using MediatR;
using Identity.Domain.Constants;

namespace Identity.Application.Identity;

public sealed class RegisterCommandHandler : IRequestHandler<RegisterCommand, TokenPairResponse>
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher _passwords;
    private readonly IJwtTokenFactory _jwt;
    private readonly IRefreshTokenRepository _tokens;
    private readonly IAuthSettings _settings;
    private readonly IClientInfo _client;
    private readonly IClock _clock;

    public RegisterCommandHandler(IUserRepository users, IPasswordHasher passwords, IJwtTokenFactory jwt, IRefreshTokenRepository tokens, IAuthSettings settings, IClientInfo client, IClock clock)
    {
        _users = users;
        _passwords = passwords;
        _jwt = jwt;
        _tokens = tokens;
        _settings = settings;
        _client = client;
        _clock = clock;
    }

    public async Task<TokenPairResponse> Handle(RegisterCommand command, CancellationToken cancellationToken)
    {
        var email = new EmailAddress(command.Email);
        if (await _users.GetByEmailAsync(email.Value, cancellationToken) is not null)
            throw AppException.Conflict(IdentityErrors.EmailTaken, "An account with this email already exists.");

        var now = _clock.UtcNow;
        var user = User.Register(email, _passwords.Hash(command.Password), command.DisplayName, UserRole.Customer, now);
        await _users.AddAsync(user, cancellationToken);
        return await AuthTokenIssuer.IssueAsync(user, _jwt, _tokens, _settings, _client, now, cancellationToken);
    }
}
