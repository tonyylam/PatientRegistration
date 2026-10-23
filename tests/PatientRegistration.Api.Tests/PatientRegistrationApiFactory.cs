using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using PatientRegistration.Infrastructure;

namespace PatientRegistration.Api.Tests;

/// <summary>
/// Boots the real Api in-process. Configuration is injected in memory rather than read
/// from appsettings.Development.json — that file is gitignored, so tests must never
/// depend on it existing.
/// </summary>
public sealed class PatientRegistrationApiFactory : WebApplicationFactory<Program>
{
    public const string ValidUsername = "tonyl";
    public const string ValidPassword = "register";

    // HS256 requires a key of at least 32 bytes; this one is test-only.
    public const string JwtKey = "integration-test-signing-key-32-bytes-min";
    public const string JwtIssuer = "PatientRegistration.Api";
    public const string JwtAudience = "PatientRegistration.Frontend";

    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Auth:Username"] = ValidUsername,
                ["Auth:Password"] = ValidPassword,
                ["Jwt:Key"] = JwtKey,
                ["Jwt:Issuer"] = JwtIssuer,
                ["Jwt:Audience"] = JwtAudience,
                ["Jwt:ExpiryMinutes"] = "5",
                ["Cors:AllowedOrigin"] = "http://localhost:5173",
            });
        });

        builder.ConfigureServices(services =>
        {
            // Swap the file-backed SQLite database for an in-memory one, kept open for the
            // lifetime of the factory so the database survives between requests.
            services.RemoveAll<DbContextOptions<PatientDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.RemoveAll<PatientDbContext>();

            _connection.Open();
            services.AddDbContext<PatientDbContext>(options => options.UseSqlite(_connection));

            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();
            scope.ServiceProvider.GetRequiredService<PatientDbContext>().Database.EnsureCreated();
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _connection.Dispose();
        }
    }
}
