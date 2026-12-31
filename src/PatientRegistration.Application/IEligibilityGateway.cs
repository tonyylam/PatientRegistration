namespace PatientRegistration.Application;

/// <summary>
/// Port to an insurer's eligibility service. Practice component for the Week 3 test-double
/// exercises: nothing in the API uses it yet, and no real implementation exists.
/// </summary>
public interface IEligibilityGateway
{
    Task<EligibilityReply> CheckAsync(string memberId, DateOnly dateOfService, CancellationToken ct);
}
