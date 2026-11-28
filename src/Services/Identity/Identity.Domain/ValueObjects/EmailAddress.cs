using System.Net.Mail;
using Identity.Domain.Common;
using Identity.Domain.Constants;

namespace Identity.Domain.ValueObjects;

public readonly record struct EmailAddress
{
    public const int MaxLength = 256;

    public string Value { get; }

    public EmailAddress(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException(IdentityErrors.EmailRequired, "Email is required.");

        var normalized = value.Trim().ToLowerInvariant();
        if (normalized.Length > MaxLength)
            throw new DomainException(IdentityErrors.EmailLength, "Email is too long.");

        try
        {
            var parsed = new MailAddress(normalized);
            if (parsed.Address != normalized)
                throw new DomainException(IdentityErrors.EmailFormat, "Email is not valid.");
        }
        catch (FormatException)
        {
            throw new DomainException(IdentityErrors.EmailFormat, "Email is not valid.");
        }

        Value = normalized;
    }

    public override string ToString() => Value;
}
