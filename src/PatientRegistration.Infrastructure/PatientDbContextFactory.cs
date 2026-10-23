using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PatientRegistration.Infrastructure;

/// <summary>
/// Used only by the `dotnet ef` CLI at design time, so migrations can be generated
/// without pointing the tool at the Api startup project. Never used at runtime — the Api
/// configures PatientDbContext through DI instead.
/// </summary>
public sealed class PatientDbContextFactory : IDesignTimeDbContextFactory<PatientDbContext>
{
    public PatientDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<PatientDbContext>()
            .UseSqlite("Data Source=patients-design-time.db")
            .Options);
}
