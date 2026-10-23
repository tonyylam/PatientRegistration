using PatientRegistration.Domain;

namespace PatientRegistration.Application;

/// <summary>
/// Outbound DTO. No domain type ever crosses the Application boundary outward.
/// </summary>
public sealed record PatientResponse(
    Guid Id,
    string FirstName,
    string LastName,
    DateOnly DateOfBirth,
    string Sex,
    string? PhoneNumber,
    string? Email,
    string Street,
    string City,
    string State,
    string PostalCode)
{
    public static PatientResponse FromPatient(Patient patient) => new(
        Id: patient.Id,
        FirstName: patient.Name.FirstName,
        LastName: patient.Name.LastName,
        DateOfBirth: patient.DateOfBirth,
        Sex: patient.Sex.ToString(),
        PhoneNumber: patient.Contact?.PhoneNumber,
        Email: patient.Contact?.Email,
        Street: patient.Address.Street,
        City: patient.Address.City,
        State: patient.Address.State,
        PostalCode: patient.Address.PostalCode);
}
