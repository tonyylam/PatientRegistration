using Microsoft.Extensions.Time.Testing;
using PatientRegistration.Domain;

namespace PatientRegistration.Application.Tests;

public class PatientHandlerTests
{
    private static readonly FakeTimeProvider Clock = new(new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero));

    private static RegisterPatientRequest ValidRequest() => new(
        FirstName: "Ada",
        LastName: "Lovelace",
        DateOfBirth: new DateOnly(1815, 12, 10),
        Sex: Sex.Female,
        PhoneNumber: "555-0100",
        Email: "ada@example.com",
        Street: "1 Main St",
        City: "Springfield",
        State: "IL",
        PostalCode: "62701");

    [Fact]
    public async Task Register_returns_a_response_describing_the_new_patient()
    {
        var repository = new FakePatientRepository();
        var handler = new RegisterPatientHandler(repository, Clock);

        var response = await handler.HandleAsync(ValidRequest(), CancellationToken.None);

        Assert.NotEqual(Guid.Empty, response.Id);
        Assert.Equal("Ada", response.FirstName);
        Assert.Equal("Lovelace", response.LastName);
        Assert.Equal(new DateOnly(1815, 12, 10), response.DateOfBirth);
        Assert.Equal("Female", response.Sex);
        Assert.Equal("555-0100", response.PhoneNumber);
        Assert.Equal("ada@example.com", response.Email);
        Assert.Equal("1 Main St", response.Street);
        Assert.Equal("Springfield", response.City);
        Assert.Equal("IL", response.State);
        Assert.Equal("62701", response.PostalCode);
    }

    [Fact]
    public async Task Register_then_get_round_trips_the_patient()
    {
        var repository = new FakePatientRepository();
        var registered = await new RegisterPatientHandler(repository, Clock)
            .HandleAsync(ValidRequest(), CancellationToken.None);

        var fetched = await new GetPatientHandler(repository)
            .HandleAsync(registered.Id, CancellationToken.None);

        Assert.NotNull(fetched);
        Assert.Equal(registered, fetched);
    }

    [Fact]
    public async Task Get_returns_null_for_an_unknown_id()
    {
        var repository = new FakePatientRepository();

        var fetched = await new GetPatientHandler(repository)
            .HandleAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(fetched);
    }

    [Fact]
    public async Task List_returns_every_registered_patient()
    {
        var repository = new FakePatientRepository();
        var registerHandler = new RegisterPatientHandler(repository, Clock);
        await registerHandler.HandleAsync(ValidRequest(), CancellationToken.None);
        await registerHandler.HandleAsync(
            ValidRequest() with { FirstName = "Grace", LastName = "Hopper" },
            CancellationToken.None);

        var patients = await new ListPatientsHandler(repository).HandleAsync(CancellationToken.None);

        Assert.Equal(2, patients.Count);
        Assert.Contains(patients, p => p.FirstName == "Ada");
        Assert.Contains(patients, p => p.FirstName == "Grace");
    }

    [Fact]
    public async Task List_returns_an_empty_collection_when_nothing_is_registered()
    {
        var patients = await new ListPatientsHandler(new FakePatientRepository())
            .HandleAsync(CancellationToken.None);

        Assert.Empty(patients);
    }

    [Fact]
    public async Task Register_surfaces_domain_validation_failures()
    {
        var repository = new FakePatientRepository();
        var handler = new RegisterPatientHandler(repository, Clock);
        var futureDateOfBirth = DateOnly.FromDateTime(Clock.GetUtcNow().UtcDateTime).AddDays(1);

        var exception = await Assert.ThrowsAsync<DomainValidationException>(
            () => handler.HandleAsync(
                ValidRequest() with { DateOfBirth = futureDateOfBirth },
                CancellationToken.None));

        Assert.Equal("Date of birth cannot be in the future.", exception.Message);
    }

    [Fact]
    public async Task Register_does_not_persist_an_invalid_patient()
    {
        var repository = new FakePatientRepository();
        var handler = new RegisterPatientHandler(repository, Clock);

        await Assert.ThrowsAsync<DomainValidationException>(
            () => handler.HandleAsync(
                ValidRequest() with { PhoneNumber = null, Email = null },
                CancellationToken.None));

        var patients = await new ListPatientsHandler(repository).HandleAsync(CancellationToken.None);
        Assert.Empty(patients);
    }

    [Fact]
    public async Task Register_lets_a_repository_failure_propagate()
    {
        var failure = new InvalidOperationException("The database is unavailable.");
        var handler = new RegisterPatientHandler(new FailingPatientRepository(failure), Clock);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.HandleAsync(ValidRequest(), CancellationToken.None));

        Assert.Same(failure, exception);
    }

    [Fact]
    public async Task Get_lets_a_repository_failure_propagate()
    {
        var failure = new InvalidOperationException("The database is unavailable.");
        var handler = new GetPatientHandler(new FailingPatientRepository(failure));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.HandleAsync(Guid.NewGuid(), CancellationToken.None));

        Assert.Same(failure, exception);
    }

    [Fact]
    public async Task Handlers_forward_the_cancellation_token_to_the_repository()
    {
        var repository = new FakePatientRepository();
        using var cts = new CancellationTokenSource();

        await new RegisterPatientHandler(repository, Clock).HandleAsync(ValidRequest(), cts.Token);

        Assert.Equal(cts.Token, repository.LastTokenReceived);
    }
}
