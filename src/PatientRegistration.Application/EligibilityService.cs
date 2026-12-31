namespace PatientRegistration.Application;

public sealed class EligibilityService(IEligibilityGateway gateway)
{
    public async Task<EligibilityResult> CheckAsync(
        string memberId,
        DateOnly dateOfService,
        CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(memberId);

        try
        {
            var reply = await gateway.CheckAsync(memberId, dateOfService, ct);

            // Only a recognised status is trusted. Anything else (including a value the
            // gateway added later) is Unknown, never a silent Eligible.
            return reply.Status switch
            {
                CoverageStatus.Active => EligibilityResult.Eligible,
                CoverageStatus.Inactive => EligibilityResult.NotEligible,
                _ => EligibilityResult.Unknown,
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or TimeoutException)
        {
            // The insurer is unreachable or too slow. The front desk needs an answer, so the
            // failure becomes Unknown instead of propagating (risk R2 in the risk matrix).
            return EligibilityResult.Unknown;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            // A timeout inside the gateway (for example an HttpClient timeout) surfaces as a
            // cancellation the caller did not ask for. If the caller cancelled, it propagates.
            return EligibilityResult.Unknown;
        }
    }
}
