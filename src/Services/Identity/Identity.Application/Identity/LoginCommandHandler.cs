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

public sealed class LoginCommandHandler : IRequestHandler<LoginCommand, TokenPairResponse>
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher _passwords;
    private readonly IJwtTokenFactory _jwt;
    private readonly IRefreshTokenRepository _tokens;
    private readonly IAuthSettings _settings;
    private readonly IClientInfo _client;
    private readonly IClock _clock;

    public LoginCommandHandler(IUserRepository users, IPasswordHasher passwords, IJwtTokenFactory jwt, IRefreshTokenRepository tokens, IAuthSettings settings, IClientInfo client, IClock clock)
    {
        _users = users;
        _passwords = passwords;
        _jwt = jwt;
        _tokens = tokens;
        _settings = settings;
        _client = client;
        _clock = clock;
    }

    public async Task<TokenPairResponse> Handle(LoginCommand command, CancellationToken cancellationToken)
    {
        EmailAddress email;
        try
        {
            email = new EmailAddress(command.Email);
        }
        catch (DomainException)
        {
            _passwords.VerifyUnused(command.Password);
            throw AppException.Unauthorized("Invalid email or password.");
        }

        var now = _clock.UtcNow;
        var user = await _users.GetByEmailAsync(email.Value, cancellationToken);
        if (user is null)
        {
            _passwords.VerifyUnused(command.Password);
            throw AppException.Unauthorized("Invalid email or password.");
        }

        var check = _passwords.Verify(user.PasswordHash, command.Password);
        if (check == PasswordCheckResult.Failed)
        {
            user.RecordFailedAccess(now);
            throw AppException.Unauthorized("Invalid email or password.");
        }

        try
        {
            user.EnsureCanAuthenticate(now);
        }
        catch (DomainException ex) when (ex.Code == IdentityErrors.UserLocked)
        {
            throw new AppException(423, IdentityErrors.Locked, "This account is temporarily locked.");
        }
        catch (DomainException ex) when (ex.Code == IdentityErrors.UserDisabled)
        {
            throw new AppException(403, IdentityErrors.UserDisabled, "This account is disabled.");
        }

        if (check == PasswordCheckResult.SuccessRehashNeeded)
            user.ReplacePasswordHash(_passwords.Hash(command.Password), now);

        user.RecordSuccessfulAccess(now);
        return await AuthTokenIssuer.IssueAsync(user, _jwt, _tokens, _settings, _client, now, cancellationToken);
    }
}
