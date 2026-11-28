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

public sealed class LogoutCommandValidator : AbstractValidator<LogoutCommand>
{
    public LogoutCommandValidator()
    {
        RuleFor(command => command.RefreshToken).MaximumLength(512);
        RuleFor(command => command).Must(command => command.AllDevices || !string.IsNullOrWhiteSpace(command.RefreshToken))
            .WithMessage("A refresh token is required unless logging out of all devices.");
    }
}
