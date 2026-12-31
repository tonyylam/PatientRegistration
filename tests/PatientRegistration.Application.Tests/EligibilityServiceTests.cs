namespace PatientRegistration.Application.Tests;

public class EligibilityServiceTests
{
    private static readonly DateOnly DateOfService = new(2026, 12, 30);

    [Theory]
    [InlineData(CoverageStatus.Active, EligibilityResult.Eligible)]
    [InlineData(CoverageStatus.Inactive, EligibilityResult.NotEligible)]
    [InlineData((CoverageStatus)999, EligibilityResult.Unknown)]
    public async Task Check_maps_the_gateway_status_to_a_result(CoverageStatus status, EligibilityResult expected)
    {
        var gateway = new StubEligibilityGateway(() => new EligibilityReply(status));
        var service = new EligibilityService(gateway);

        var result = await service.CheckAsync("M123456", DateOfService, CancellationToken.None);

        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task Check_throws_when_the_member_id_is_null_or_whitespace()
    {
        var gateway = new StubEligibilityGateway(() => new EligibilityReply(CoverageStatus.Active));
        var service = new EligibilityService(gateway);

        await Assert.ThrowsAsync<ArgumentException>(() => service.CheckAsync("", DateOfService,
            CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() => service.CheckAsync(" ", DateOfService,
            CancellationToken.None));
    }

    [Fact]
    public async Task Check_propagates_the_caller_cancellation()
    {
        var gateway = new StubEligibilityGateway(() => throw new OperationCanceledException());
        var service = new EligibilityService(gateway);
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        
        await Assert.ThrowsAsync<OperationCanceledException>(async () => await service.CheckAsync("M123456", DateOfService, cts.Token));
    }

    [Fact]
    public async Task Check_returns_unknown_when_the_gateway_throws_an_http_request_exception()
    {
        var gateway = new StubEligibilityGateway(() => throw new HttpRequestException());
        var service = new EligibilityService(gateway);

        var result = await service.CheckAsync("M123456", DateOfService, CancellationToken.None);

        Assert.Equal(EligibilityResult.Unknown, result);
    }

    [Fact]
    public async Task Check_returns_unknown_when_the_gateway_throws_a_timeout_exception()
    {
        var gateway = new StubEligibilityGateway(() => throw new TimeoutException());
        var service = new EligibilityService(gateway);

        var result = await service.CheckAsync("M123456", DateOfService, CancellationToken.None);

        Assert.Equal(EligibilityResult.Unknown, result);
    }

    [Fact]
    public async Task Check_returns_unknown_when_the_gateway_throws_an_operation_canceled_exception()
    {
        var gateway = new StubEligibilityGateway(() => throw new OperationCanceledException());
        var service = new EligibilityService(gateway);

        var result = await service.CheckAsync("M123456", DateOfService, CancellationToken.None);

        Assert.Equal(EligibilityResult.Unknown, result);
    }

    [Fact]
    public async Task Check_passes_the_member_id_date_and_token_to_the_gateway()
    {
        var gateway = new SpyEligibilityGateway(new EligibilityReply(CoverageStatus.Active));
        var service = new EligibilityService(gateway);
        using var cts = new CancellationTokenSource();

        await service.CheckAsync("M123456", DateOfService, cts.Token);

        Assert.Equal("M123456", gateway.LastMemberId);
        Assert.Equal(DateOfService, gateway.LastDateOfService);
        Assert.Equal(cts.Token, gateway.LastToken);
        Assert.Equal(1, gateway.CallCount);
    }

    [Fact]
    public async Task Check_does_not_hide_an_unexpected_gateway_failure()
    {
        var gateway = new StubEligibilityGateway(() => throw new InvalidOperationException());
        var service = new EligibilityService(gateway);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CheckAsync("M123456", DateOfService, CancellationToken.None));
    }
}
