namespace PatientRegistration.Application.Tests;

/// <summary>
/// A spy: it answers like a stub, and also records the arguments it received so a test can
/// check afterwards what the service actually sent.
/// </summary>
internal sealed class SpyEligibilityGateway(EligibilityReply reply) : IEligibilityGateway
{
    public int CallCount { get; private set; }

    public string? LastMemberId { get; private set; }

    public DateOnly? LastDateOfService { get; private set; }

    public CancellationToken LastToken { get; private set; }

    public Task<EligibilityReply> CheckAsync(string memberId, DateOnly dateOfService, CancellationToken ct)
    {
        CallCount++;
        LastMemberId = memberId;
        LastDateOfService = dateOfService;
        LastToken = ct;
        return Task.FromResult(reply);
    }
}