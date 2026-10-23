# Patient Registration — Backend Design

## Purpose

A basic patient registration backend demonstrating domain-driven design
(DDD) layering in C#/.NET. Scope: register a patient, list all patients,
view a single patient's details. No auth, no frontend (frontend is out
of scope for this spec — recommendation only: React+TypeScript, or
Blazor to stay all-C#).

## Solution layout

```
PatientRegistration.sln
src/
  PatientRegistration.Domain/
  PatientRegistration.Application/
  PatientRegistration.Infrastructure/
  PatientRegistration.Api/
tests/
  PatientRegistration.Domain.Tests/
  PatientRegistration.Application.Tests/
```

Dependency direction: Api → Application → Domain. Infrastructure →
Domain (implements Domain interfaces) and is wired into Api only via DI
at startup. Domain has no project references.

## Domain layer (`PatientRegistration.Domain`)

**Aggregate root: `Patient`**
- `Id` (Guid)
- `Name` (value object `PatientName`: `FirstName`, `LastName` — both required, non-empty)
- `DateOfBirth` (DateOnly — must not be in the future)
- `Sex` (enum: `Male`, `Female`, `Other`, `Unspecified`)
- `Contact` (value object `ContactInfo`: `PhoneNumber?`, `Email?` — at least one of the two must be present; `Email`, if present, must match a basic email format)
- `Address` (value object `Address`: `Street`, `City`, `State`, `PostalCode` — all required)

Construction goes through a static factory (`Patient.Register(...)`)
that validates all invariants and throws `DomainValidationException` on
violation, rather than a public constructor. Value objects validate
their own invariants in their constructors.

**Repository interface**
```csharp
public interface IPatientRepository
{
    Task AddAsync(Patient patient, CancellationToken ct);
    Task<Patient?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Patient>> ListAsync(CancellationToken ct);
}
```

## Application layer (`PatientRegistration.Application`)

Use-case handlers, one class per use case, each taking a request DTO
and returning a response DTO — no domain types cross the Application
boundary outward.

- `RegisterPatientHandler` — takes `RegisterPatientRequest` (flat DTO:
  first name, last name, DOB, sex, phone, email, street, city, state,
  postal code), calls `Patient.Register(...)`, persists via
  `IPatientRepository.AddAsync`, returns `PatientResponse`.
- `GetPatientHandler` — takes an `Id`, returns `PatientResponse?`.
- `ListPatientsHandler` — returns `IReadOnlyList<PatientResponse>`.

`DomainValidationException` thrown by the Domain layer propagates
through Application untouched; the Api layer is responsible for
translating it to an HTTP response.

## Infrastructure layer (`PatientRegistration.Infrastructure`)

- `PatientDbContext : DbContext` — one `DbSet<Patient>`, with EF Core
  owned-entity mapping for the three value objects (`PatientName`,
  `ContactInfo`, `Address`) so they persist as columns on the `Patients`
  table rather than separate tables.
- `PatientRepository : IPatientRepository` — straightforward EF Core
  implementation.
- SQLite file database (`patients.db`), connection string in
  `appsettings.json`. EF Core migrations checked into the project;
  `Program.cs` applies pending migrations on startup (acceptable for a
  basic/demo app; would move to an explicit deploy step in production).

## Api layer (`PatientRegistration.Api`)

- `PatientsController` with three actions mapping directly to the three
  Application handlers:
  - `POST /api/patients` → `RegisterPatientHandler` → `201 Created` with
    the new patient's `PatientResponse`, or `400` on validation failure.
  - `GET /api/patients` → `ListPatientsHandler` → `200` with the list.
  - `GET /api/patients/{id}` → `GetPatientHandler` → `200` with the
    patient, or `404` if not found.
- Global exception-handling middleware: catches `DomainValidationException`
  → `400 Bad Request` with the exception message; everything else →
  `500` (no stack traces leaked).
- Swagger/OpenAPI enabled for manual testing (`/swagger`).
- DI wiring in `Program.cs`: registers `PatientDbContext`,
  `IPatientRepository` → `PatientRepository`, and the three handlers.

## Testing

- `PatientRegistration.Domain.Tests` (xUnit): invariant tests for
  `Patient.Register` and the three value objects — valid construction,
  each individual invalid-input case (future DOB, missing name, no
  contact method, bad email format, missing address field).
- `PatientRegistration.Application.Tests` (xUnit): handler tests using
  a fake/in-memory `IPatientRepository` — register-then-get round trip,
  list returns all registered patients, get-by-missing-id returns null,
  register with invalid input surfaces the domain exception.
- No integration/API-level tests in this basic scope — Swagger covers
  manual end-to-end verification of the Api layer.

## Out of scope (explicitly)

- Authentication/authorization
- Editing or deactivating patients
- Frontend implementation (recommendation only, see Purpose)
- Production-grade migration/deployment pipeline
