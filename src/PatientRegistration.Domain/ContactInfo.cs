using System.Text.RegularExpressions;

namespace PatientRegistration.Domain;

public sealed record ContactInfo
{
    // Deliberately a loose "looks like an email" check, not RFC 5322. A stricter
    // regex buys nothing here and makes tests brittle.
    private static readonly Regex EmailPattern =
        new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    public ContactInfo(string? phoneNumber, string? email)
    {
        var hasPhone = !string.IsNullOrWhiteSpace(phoneNumber);
        var hasEmail = !string.IsNullOrWhiteSpace(email);

        if (!hasPhone && !hasEmail)
        {
            throw new DomainValidationException(
                "At least one contact method (phone number or email) is required.");
        }

        if (hasEmail && !EmailPattern.IsMatch(email!))
        {
            throw new DomainValidationException("Email is not a valid email address.");
        }

        PhoneNumber = hasPhone ? phoneNumber : null;
        Email = hasEmail ? email : null;
    }

    public string? PhoneNumber { get; }

    public string? Email { get; }
}
