using PatientRegistration.Domain;

namespace PatientRegistration.Application;

/// <summary>
/// Flat inbound DTO. Deliberately primitive-only: domain value objects are constructed
/// inside the handler so that validation happens in the domain, not at the boundary.
/// </summary>
public sealed record RegisterPatientRequest(
    string FirstName,
    string LastName,
    DateOnly DateOfBirth,
    Sex Sex,
    string? PhoneNumber,
    string? Email,
    string Street,
    string City,
    string State,
    string PostalCode);
