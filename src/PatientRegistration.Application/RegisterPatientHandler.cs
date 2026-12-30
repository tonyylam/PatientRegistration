using PatientRegistration.Domain;

namespace PatientRegistration.Application;

public sealed class RegisterPatientHandler(IPatientRepository repository, TimeProvider timeProvider)
{
    public async Task<PatientResponse> HandleAsync(RegisterPatientRequest request, CancellationToken ct)
    {
        // Each value-object constructor and Patient.Register validate fail-fast and throw
        // DomainValidationException. That exception travels untouched through this layer —
        // the Api layer turns it into a 400 ProblemDetails.
        var patient = Patient.Register(
            new PatientName(request.FirstName, request.LastName),
            request.DateOfBirth,
            request.Sex,
            new ContactInfo(request.PhoneNumber, request.Email),
            new Address(request.Street, request.City, request.State, request.PostalCode),
            timeProvider);

        await repository.AddAsync(patient, ct);

        return PatientResponse.FromPatient(patient);
    }
}
