# Patient Registration — Backend Design

## Purpose

A basic patient registration backend demonstrating domain-driven design
(DDD) layering in C#/.NET. Scope: register a patient, list all patients,
view a single patient's details. No auth, no frontend (frontend is out
of scope for this spec — recommendation only: React+TypeScript, or
Blazor to stay all-C#).

**Target framework: .NET 8, EF Core 8.0+.** This is required, not just
preferred — EF Core's `DateOnly`/`TimeOnly` → SQLite column mapping
(needed for `DateOfBirth` below) only exists from EF Core 8 onward; an
earlier version throws at model-build time.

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

`PatientName`, `ContactInfo`, and `Address` are C# `record`s (structural
equality for free, concise, and binds cleanly to EF Core 8's owned-type
constructor binding).

Construction goes through a static factory (`Patient.Register(...)`)
that validates all invariants and throws `DomainValidationException` on
violation, rather than a public constructor. Value objects validate
their own invariants in their constructors. Validation is **fail-fast**:
the first violated invariant throws immediately, rather than collecting
all violations into one exception — simpler for this scope, at the cost
of a form resubmission potentially surfacing one error at a time.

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
plus a `CancellationToken ct` and returning a response DTO — no domain
types cross the Application boundary outward. The `ct` is forwarded
unchanged to the repository call inside each handler, so it flows
controller → handler → repository with no link hardcoding
`CancellationToken.None`.

- `RegisterPatientHandler` — takes `RegisterPatientRequest` (flat DTO:
  first name, last name, DOB, sex, phone, email, street, city, state,
  postal code) and a `CancellationToken`, calls `Patient.Register(...)`,
  persists via `IPatientRepository.AddAsync`, returns `PatientResponse`.
- `GetPatientHandler` — takes an `Id` and a `CancellationToken`, returns
  `PatientResponse?`.
- `ListPatientsHandler` — takes a `CancellationToken`, returns
  `IReadOnlyList<PatientResponse>`.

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
  Application handlers. Each action takes a `CancellationToken`
  parameter (ASP.NET Core model-binds it from the request automatically)
  and forwards it to its handler call:
  - `POST /api/patients` → `RegisterPatientHandler` → `201 Created` with
    the new patient's `PatientResponse`, or `400` on validation failure.
  - `GET /api/patients` → `ListPatientsHandler` → `200` with the list.
  - `GET /api/patients/{id}` → `GetPatientHandler` → `200` with the
    patient, or `404` if not found.
- Global exception-handling middleware: catches `DomainValidationException`
  → `400 Bad Request` as an ASP.NET Core `ProblemDetails` body (via
  `ValidationProblem`/`AddProblemDetails()` — the framework-standard
  shape, not a bespoke JSON envelope), with the exception message in
  `detail`; everything else → `500` (no stack traces leaked).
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
- One EF Core/SQLite integration test (in
  `PatientRegistration.Application.Tests` or its own
  `PatientRegistration.Infrastructure.Tests` project): spin up
  `PatientDbContext` against a real SQLite database (temp file or
  `:memory:` connection string), register a patient through
  `PatientRepository`, retrieve it back, and assert the value objects
  (`PatientName`, `ContactInfo`, `Address`) round-trip correctly. This
  is the one place owned-entity mapping actually gets exercised —
  Domain/Application unit tests never touch EF Core, so without this
  the riskiest part of the stack (EF Core owned-type-to-SQLite column
  mapping) has zero automated coverage.
- No further integration/API-level tests in this basic scope — Swagger
  covers manual end-to-end verification of the Api layer.

## Out of scope (explicitly)

- Authentication/authorization
- Editing or deactivating patients
- Frontend implementation (recommendation only, see Purpose)
- Production-grade migration/deployment pipeline
- Duplicate-patient detection — two patients can legitimately share a
  name and date of birth; no uniqueness check is intentional, not an
  oversight
