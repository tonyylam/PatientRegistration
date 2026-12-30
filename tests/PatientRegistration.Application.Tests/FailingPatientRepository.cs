using PatientRegistration.Domain;

namespace PatientRegistration.Application.Tests;

/// <summary>
/// Test double for a dependency that is down: every call throws the exception it was
/// given, so tests can prove how the handlers behave when persistence fails.
/// </summary>
internal sealed class FailingPatientRepository(Exception failure) : IPatientRepository
{
    public Task AddAsync(Patient patient, CancellationToken ct) => throw failure;

    public Task<Patient?> GetByIdAsync(Guid id, CancellationToken ct) => throw failure;

    public Task<IReadOnlyList<Patient>> ListAsync(CancellationToken ct) => throw failure;
}
