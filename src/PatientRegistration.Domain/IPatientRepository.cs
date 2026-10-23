namespace PatientRegistration.Domain;

/// <summary>
/// Persistence port. Declared by the domain, implemented in Infrastructure — the domain
/// never references the implementation.
/// </summary>
public interface IPatientRepository
{
    Task AddAsync(Patient patient, CancellationToken ct);

    Task<Patient?> GetByIdAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyList<Patient>> ListAsync(CancellationToken ct);
}
