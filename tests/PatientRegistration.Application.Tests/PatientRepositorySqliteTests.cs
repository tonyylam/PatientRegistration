using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PatientRegistration.Domain;
using PatientRegistration.Infrastructure;

namespace PatientRegistration.Application.Tests;

/// <summary>
/// The only test that exercises EF Core's owned-type-to-SQLite column mapping. The
/// Domain and Application tests never touch EF Core, so without this the riskiest part
/// of the stack would have no automated coverage.
///
/// Uses a real SQLite in-memory database. The SqliteConnection is held open for the
/// lifetime of the test because a ":memory:" database is destroyed when its last
/// connection closes.
/// </summary>
public sealed class PatientRepositorySqliteTests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private PatientDbContext _writeContext = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        await _connection.OpenAsync();

        _writeContext = CreateContext();
        await _writeContext.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await _writeContext.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private PatientDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<PatientDbContext>().UseSqlite(_connection).Options);

    [Fact]
    public async Task Add_then_get_round_trips_every_value_object()
    {
        var patient = Patient.Register(
            new PatientName("Ada", "Lovelace"),
            new DateOnly(1815, 12, 10),
            Sex.Female,
            new ContactInfo("555-0100", "ada@example.com"),
            new Address("1 Main St", "Springfield", "IL", "62701"),
            TimeProvider.System);

        await new PatientRepository(_writeContext).AddAsync(patient, CancellationToken.None);

        // Read through a SECOND context so the assertion cannot be satisfied by EF Core's
        // identity map returning the same in-memory instance we just saved.
        await using var readContext = CreateContext();
        var reloaded = await new PatientRepository(readContext)
            .GetByIdAsync(patient.Id, CancellationToken.None);

        Assert.NotNull(reloaded);
        Assert.Equal(patient.Id, reloaded.Id);
        Assert.Equal(new PatientName("Ada", "Lovelace"), reloaded.Name);
        Assert.Equal(new DateOnly(1815, 12, 10), reloaded.DateOfBirth);
        Assert.Equal(Sex.Female, reloaded.Sex);
        Assert.Equal(new ContactInfo("555-0100", "ada@example.com"), reloaded.Contact);
        Assert.Equal(new Address("1 Main St", "Springfield", "IL", "62701"), reloaded.Address);
    }

    [Fact]
    public async Task Round_trips_a_patient_whose_email_is_null()
    {
        var patient = Patient.Register(
            new PatientName("Grace", "Hopper"),
            new DateOnly(1906, 12, 9),
            Sex.Female,
            new ContactInfo("555-0199", null),
            new Address("2 Oak Ave", "Arlington", "VA", "22201"),
            TimeProvider.System);

        await new PatientRepository(_writeContext).AddAsync(patient, CancellationToken.None);

        await using var readContext = CreateContext();
        var reloaded = await new PatientRepository(readContext)
            .GetByIdAsync(patient.Id, CancellationToken.None);

        Assert.NotNull(reloaded);
        Assert.Equal("555-0199", reloaded.Contact.PhoneNumber);
        Assert.Null(reloaded.Contact.Email);
    }

    [Fact]
    public async Task Get_returns_null_for_an_unknown_id()
    {
        var reloaded = await new PatientRepository(_writeContext)
            .GetByIdAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(reloaded);
    }

    [Fact]
    public async Task List_returns_every_saved_patient()
    {
        var repository = new PatientRepository(_writeContext);
        await repository.AddAsync(
            Patient.Register(
                new PatientName("Ada", "Lovelace"),
                new DateOnly(1815, 12, 10),
                Sex.Female,
                new ContactInfo("555-0100", null),
                new Address("1 Main St", "Springfield", "IL", "62701"),
                TimeProvider.System),
            CancellationToken.None);
        await repository.AddAsync(
            Patient.Register(
                new PatientName("Alan", "Turing"),
                new DateOnly(1912, 6, 23),
                Sex.Male,
                new ContactInfo(null, "alan@example.com"),
                new Address("3 Elm Rd", "Wilmslow", "CHS", "SK9"),
                TimeProvider.System),
            CancellationToken.None);

        await using var readContext = CreateContext();
        var patients = await new PatientRepository(readContext).ListAsync(CancellationToken.None);

        Assert.Equal(2, patients.Count);
        Assert.Contains(patients, p => p.Name.LastName == "Lovelace");
        Assert.Contains(patients, p => p.Name.LastName == "Turing");
    }

    [Fact]
    public async Task Sex_is_persisted_as_its_name_not_its_numeric_value()
    {
        var patient = Patient.Register(
            new PatientName("Ada", "Lovelace"),
            new DateOnly(1815, 12, 10),
            Sex.Female,
            new ContactInfo("555-0100", null),
            new Address("1 Main St", "Springfield", "IL", "62701"),
            TimeProvider.System);
        await new PatientRepository(_writeContext).AddAsync(patient, CancellationToken.None);

        // Microsoft.EntityFrameworkCore.Sqlite stores Guid columns as upper-invariant TEXT
        // (confirmed by inspecting the raw stored value), while Guid.ToString() produces
        // lowercase. SQLite's default TEXT comparison is case-sensitive, so the WHERE
        // clause needs COLLATE NOCASE to find the row — the point of this test is the Sex
        // column's stored value, not the Id lookup mechanism.
        await using var command = _connection.CreateCommand();
        command.CommandText = "SELECT Sex FROM Patients WHERE Id = $id COLLATE NOCASE";
        command.Parameters.AddWithValue("$id", patient.Id.ToString());
        var storedValue = (string?)await command.ExecuteScalarAsync();

        Assert.Equal("Female", storedValue);
    }
}
