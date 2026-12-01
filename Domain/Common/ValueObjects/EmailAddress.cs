using System.Text.RegularExpressions;
using ErpMinero.Domain.Common;

namespace ErpMinero.Domain.Common.ValueObjects;

public sealed record EmailAddress
{
    private static readonly Regex EmailRegex = new(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public string Value { get; }

    private EmailAddress(string value)
    {
        Value = value;
    }

    public static EmailAddress Create(string rawEmail)
    {
        if (string.IsNullOrWhiteSpace(rawEmail))
        {
            throw DomainException.Validation("email.empty", "Email is required.");
        }

        var normalized = rawEmail.Trim().ToLowerInvariant();
        if (normalized.Length > 150)
        {
            throw DomainException.Validation("email.too_long", "Email cannot exceed 150 characters.");
        }

        if (!EmailRegex.IsMatch(normalized))
        {
            throw DomainException.Validation("email.invalid_format", "Email format is invalid.");
        }

        return new EmailAddress(normalized);
    }

    public override string ToString() => Value;
}
