namespace PatientRegistration.Application.Tests;

/// <summary>
/// A stub: it only answers. The function it is given decides the answer, so a test can
/// make it return a reply or throw, and the stub records nothing about how it was called.
/// </summary>
internal sealed class StubEligibilityGateway(Func<EligibilityReply> answer) : IEligibilityGateway
{
    public Task<EligibilityReply> CheckAsync(string memberId, DateOnly dateOfService, CancellationToken ct)
        => Task.FromResult(answer());
}
