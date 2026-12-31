namespace PatientRegistration.Application;

/// <summary>What the insurer's service says about coverage on the date of service.</summary>
public enum CoverageStatus
{
    Active,
    Inactive,
}

public sealed record EligibilityReply(CoverageStatus Status);
