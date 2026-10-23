namespace PatientRegistration.Domain;

/// <summary>
/// Thrown when a domain invariant is violated. Validation is fail-fast: the first
/// violated invariant throws, rather than collecting every violation.
/// </summary>
public sealed class DomainValidationException : Exception
{
    public DomainValidationException(string message) : base(message)
    {
    }
}
