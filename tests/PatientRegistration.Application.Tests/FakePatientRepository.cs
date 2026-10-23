using PatientRegistration.Domain;

namespace PatientRegistration.Application.Tests;

/// <summary>
/// Hand-written in-memory test double. It also records the CancellationToken it was
/// handed, so tests can prove the handlers forward the token instead of silently
/// passing CancellationToken.None.
/// </summary>
internal sealed class FakePatientRepository : IPatientRepository
{
    private readonly List<Patient> _patients = new();

    public CancellationToken LastTokenReceived { get; private set; }

    public Task AddAsync(Patient patient, CancellationToken ct)
    {
        LastTokenReceived = ct;
        _patients.Add(patient);
        return Task.CompletedTask;
    }

    public Task<Patient?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        LastTokenReceived = ct;
        return Task.FromResult(_patients.SingleOrDefault(p => p.Id == id));
    }

    public Task<IReadOnlyList<Patient>> ListAsync(CancellationToken ct)
    {
        LastTokenReceived = ct;
        return Task.FromResult<IReadOnlyList<Patient>>(_patients.ToList());
    }
}
