namespace PatientRegistration.Api;

/// <summary>
/// The single hardcoded credential pair, bound from the Auth:* configuration section so
/// the values are never literals in code.
/// </summary>
public sealed class AuthCredentialsOptions
{
    public const string SectionName = "Auth";

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
