using PatientRegistration.Domain;

namespace PatientRegistration.Application;

public sealed class ListPatientsHandler(IPatientRepository repository)
{
    public async Task<IReadOnlyList<PatientResponse>> HandleAsync(CancellationToken ct)
    {
        var patients = await repository.ListAsync(ct);

        return patients.Select(PatientResponse.FromPatient).ToList();
    }
}
