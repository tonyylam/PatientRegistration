using System.ComponentModel.DataAnnotations;

namespace PatientRegistration.Api;

public sealed record LoginRequest
{
    /// <remarks>
    /// [Required] rejects null, empty, and whitespace-only strings, so blank credentials
    /// are turned into a 400 ValidationProblemDetails by [ApiController] before the action
    /// body runs — they never reach the credential comparison.
    /// </remarks>
    [Required]
    public string Username { get; init; } = string.Empty;

    [Required]
    public string Password { get; init; } = string.Empty;
}
