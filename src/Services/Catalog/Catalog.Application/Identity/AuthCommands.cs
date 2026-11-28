using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Catalog;
using Catalog.Application.Common;
using Catalog.Domain.Enums;
using Catalog.Domain.Common;
using Catalog.Domain.Identity;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Identity;

public sealed record RegisterCommand(string Email, string Password, string DisplayName) : ICommand<TokenPairResponse>;

public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(command => command.Email).NotEmpty().MaximumLength(EmailAddress.MaxLength).EmailAddress();
        RuleFor(command => command.Password).NotEmpty().MinimumLength(8).MaximumLength(128)
            .Matches("[A-Z]").WithMessage("Password must contain an uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain a lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain a digit.");
        RuleFor(command => command.DisplayName).NotEmpty().MaximumLength(User.MaxDisplayNameLength);
    }
}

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
            throw AppException.Conflict("email.taken", "An account with this email already exists.");

        var now = _clock.UtcNow;
        var user = User.Register(email, _passwords.Hash(command.Password), command.DisplayName, UserRole.Customer, now);
        await _users.AddAsync(user, cancellationToken);
        return await AuthTokenIssuer.IssueAsync(user, _jwt, _tokens, _settings, _client, now, cancellationToken);
    }
}

public sealed record LoginCommand(string Email, string Password) : ICommand<TokenPairResponse>;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(command => command.Email).NotEmpty().MaximumLength(EmailAddress.MaxLength);
        RuleFor(command => command.Password).NotEmpty().MaximumLength(128);
    }
}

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
        catch (DomainException ex) when (ex.Code == "user.locked")
        {
            throw new AppException(423, ex.Code, "This account is temporarily locked.");
        }
        catch (DomainException ex) when (ex.Code == "user.disabled")
        {
            throw new AppException(403, ex.Code, "This account is disabled.");
        }

        if (check == PasswordCheckResult.SuccessRehashNeeded)
            user.ReplacePasswordHash(_passwords.Hash(command.Password), now);

        user.RecordSuccessfulAccess(now);
        return await AuthTokenIssuer.IssueAsync(user, _jwt, _tokens, _settings, _client, now, cancellationToken);
    }
}

public sealed record RefreshTokenCommand(string RefreshToken) : ICommand<TokenPairResponse>;

public sealed class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator() => RuleFor(command => command.RefreshToken).NotEmpty().MaximumLength(512);
}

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

public sealed record RevokeTokenCommand(string RefreshToken) : ICommand<bool>;

public sealed class RevokeTokenCommandValidator : AbstractValidator<RevokeTokenCommand>
{
    public RevokeTokenCommandValidator() => RuleFor(command => command.RefreshToken).NotEmpty().MaximumLength(512);
}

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

public sealed record LogoutCommand(string? RefreshToken, bool AllDevices) : ICommand<bool>;

public sealed class LogoutCommandValidator : AbstractValidator<LogoutCommand>
{
    public LogoutCommandValidator()
    {
        RuleFor(command => command.RefreshToken).MaximumLength(512);
        RuleFor(command => command).Must(command => command.AllDevices || !string.IsNullOrWhiteSpace(command.RefreshToken))
            .WithMessage("A refresh token is required unless logging out of all devices.");
    }
}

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

public sealed record GetCurrentUserQuery : IQuery<CurrentUserResponse>;

public sealed class GetCurrentUserQueryHandler : IRequestHandler<GetCurrentUserQuery, CurrentUserResponse>
{
    private readonly ICurrentUser _currentUser;
    private readonly IUserRepository _users;

    public GetCurrentUserQueryHandler(ICurrentUser currentUser, IUserRepository users)
    {
        _currentUser = currentUser;
        _users = users;
    }

    public async Task<CurrentUserResponse> Handle(GetCurrentUserQuery query, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is null)
            throw AppException.Unauthorized("Sign in is required.");

        var user = await _users.GetByIdAsync(_currentUser.UserId.Value, cancellationToken) ?? throw AppException.Unauthorized("Sign in is required.");
        return new CurrentUserResponse(
            user.Id,
            user.Email.Value,
            user.DisplayName,
            user.GetRoles().Select(role => role.ToString()).ToArray(),
            user.Permissions());
    }
}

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
