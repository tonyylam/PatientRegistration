using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PatientRegistration.Domain;
using PatientRegistration.Infrastructure;

namespace PatientRegistration.Application.Tests;

/// <summary>
/// Every other test in this suite builds its schema via EnsureCreated(), straight from the
/// live EF model — never via the committed migration
/// (src/PatientRegistration.Infrastructure/Migrations/*_InitialCreate.cs), which is what
/// Program.cs actually runs in dev/prod via Database.Migrate(). That means model/migration
/// drift (e.g. a column added to the model but never captured in a new migration) would go
/// completely undetected by `dotnet test`. This test closes that gap by applying the real
/// migration to a real file-backed SQLite database (migrations cannot be applied cleanly
/// against ":memory:") and round-tripping a patient through it.
/// </summary>
public sealed class PatientRepositoryMigrationTests : IAsyncLifetime
{
    private readonly string _databasePath = Path.Combine(
        Path.GetTempPath(), $"patient-registration-migration-test-{Guid.NewGuid():N}.db");

    private PatientDbContext _writeContext = null!;

    public async Task InitializeAsync()
    {
        _writeContext = CreateContext();
        await _writeContext.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await _writeContext.DisposeAsync();

        // Microsoft.Data.Sqlite pools connections by connection string, so the underlying
        // file handle can outlive the DbContext that opened it. Clear the pool first or the
        // delete below intermittently fails with "being used by another process".
        SqliteConnection.ClearAllPools();

        if (File.Exists(_databasePath))
        {
            File.Delete(_databasePath);
        }
    }

    private PatientDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<PatientDbContext>()
            .UseSqlite($"DataSource={_databasePath}")
            .Options);

    [Fact]
    public async Task The_committed_migration_produces_a_schema_that_round_trips_a_patient()
    {
        var patient = Patient.Register(
            new PatientName("Ada", "Lovelace"),
            new DateOnly(1815, 12, 10),
            Sex.Female,
            new ContactInfo("555-0100", "ada@example.com"),
            new Address("1 Main St", "Springfield", "IL", "62701"),
            TimeProvider.System);

        await new PatientRepository(_writeContext).AddAsync(patient, CancellationToken.None);

        // Read through a SECOND context (same underlying file) so the assertion cannot be
        // satisfied by EF Core's identity map returning the same in-memory instance we just
        // saved — it must actually come back out of the migrated schema.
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
}
