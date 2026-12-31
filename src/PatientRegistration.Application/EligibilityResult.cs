namespace PatientRegistration.Application;

/// <summary>
/// What the front desk is told. Unknown means "we could not find out", and must never be
/// shown as Eligible.
/// </summary>
public enum EligibilityResult
{
    Eligible,
    NotEligible,
    Unknown,
}
