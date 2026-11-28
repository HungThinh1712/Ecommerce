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

public sealed class RevokeTokenCommandValidator : AbstractValidator<RevokeTokenCommand>
{
    public RevokeTokenCommandValidator() => RuleFor(command => command.RefreshToken).NotEmpty().MaximumLength(512);
}
