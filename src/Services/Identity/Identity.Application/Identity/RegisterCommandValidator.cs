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
