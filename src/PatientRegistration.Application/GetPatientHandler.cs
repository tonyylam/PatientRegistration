using PatientRegistration.Domain;

namespace PatientRegistration.Application;

public sealed class GetPatientHandler(IPatientRepository repository)
{
    public async Task<PatientResponse?> HandleAsync(Guid id, CancellationToken ct)
    {
        var patient = await repository.GetByIdAsync(id, ct);

        return patient is null ? null : PatientResponse.FromPatient(patient);
    }
}
