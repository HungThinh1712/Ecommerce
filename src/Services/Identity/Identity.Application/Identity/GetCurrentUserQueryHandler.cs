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
