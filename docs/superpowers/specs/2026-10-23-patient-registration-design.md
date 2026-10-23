# Patient Registration — Full-Stack Design

## Purpose

A basic patient registration app demonstrating domain-driven design
(DDD) layering in C#/.NET on the backend, with a React+TypeScript
frontend in front of it. Scope: log in with a hardcoded credential,
register a patient, list all patients, view a single patient's
details. Built explicitly to practice QA testing and automation skills
— both API-level and E2E/UI testability are first-class concerns
throughout this spec, not an afterthought.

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
  PatientRegistration.Api.Tests/
frontend/
  src/
    pages/
    context/
    api/
  e2e/
```

Dependency direction: Api → Application → Domain. Infrastructure →
Domain (implements Domain interfaces) and is wired into Api only via DI
at startup. Domain has no project references. `frontend/` is a
separate Vite project with no build-time dependency on the .NET
solution — it talks to the Api over HTTP only.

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

## Authentication (`PatientRegistration.Api` only — no Domain/Application changes)

Login isn't domain logic — no aggregate, no persistence, no business
invariant — so it stays entirely in the Api layer rather than forcing a
vestigial "User" concept into Domain/Application.

- `AuthController` with `POST /api/auth/login` — takes
  `{ username, password }` (model-validated as required, so an empty
  field returns `400` via `ProblemDetails` before the handler runs).
  Compares against hardcoded credentials (`tonyl` / `register`) read
  from configuration (`Auth:Username` / `Auth:Password`) rather than a
  literal in code. On match, returns `200 { token }`; on mismatch,
  `401` with the generic message `"Invalid username or password"`
  (doesn't reveal which field was wrong).
- Token is a JWT issued via `System.IdentityModel.Tokens.Jwt`, signed
  with a key from configuration, 5-minute expiry — short enough that
  expiry is realistically exercisable in a test (e.g. an E2E test can
  wait it out, or a unit test can issue a token with a past expiry
  directly) rather than a claim that's never actually verified.
- **Secret handling:** the JWT signing key and `Auth:Username`/
  `Auth:Password` live in `appsettings.Development.json`, which is
  added to `.gitignore` — not in the committed `appsettings.json`. A
  checked-in `appsettings.Development.json.example` documents the
  expected keys. (The hardcoded credential *values* being simple/known
  is an intentional demo simplification; the signing key specifically
  should not ship in source control even for a demo, since keeping it
  out costs nothing.)
- `Program.cs` wires `AddAuthentication().AddJwtBearer(...)` against
  that signing key. `[Authorize]` is added to all three
  `PatientsController` actions.
- CORS: `Program.cs` adds an explicit policy allowing the Vite dev
  server origin (`http://localhost:5173`) for all `/api/*` requests —
  without this, every frontend request fails locally with a CORS
  error before auth is even relevant.

## Api layer (`PatientRegistration.Api`)

- `PatientsController` with three actions mapping directly to the three
  Application handlers, each decorated with `[Authorize]` (see
  Authentication above). Each action takes a `CancellationToken`
  parameter (ASP.NET Core model-binds it from the request automatically)
  and forwards it to its handler call:
  - `POST /api/patients` → `RegisterPatientHandler` → `201 Created` with
    the new patient's `PatientResponse`, or `400` on validation failure.
  - `GET /api/patients` → `ListPatientsHandler` → `200` with the list.
  - `GET /api/patients/{id}` → `GetPatientHandler` → `200` with the
    patient, or `404` if not found.
  - Any request without a valid bearer token → `401` (handled by the
    JWT bearer middleware before the action runs).
- Global exception-handling middleware: catches `DomainValidationException`
  → `400 Bad Request` as an ASP.NET Core `ProblemDetails` body (via
  `ValidationProblem`/`AddProblemDetails()` — the framework-standard
  shape, not a bespoke JSON envelope), with the exception message in
  `detail`; everything else → `500` (no stack traces leaked).
- `UseHttpsRedirection()` enabled.
- Swagger/OpenAPI enabled for manual testing (`/swagger`), configured
  with a bearer-token auth button so `/api/patients` can still be
  exercised manually after logging in via `/api/auth/login`.
- DI wiring in `Program.cs`: registers `PatientDbContext`,
  `IPatientRepository` → `PatientRepository`, JWT bearer auth, the CORS
  policy, and the four handlers (three patient handlers + login).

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
- `PatientRegistration.Api.Tests` (xUnit, using `WebApplicationFactory`
  for an in-process test server):
  - `AuthController`: valid login returns `200` with a token; wrong
    username returns `401` with the generic message; wrong password
    returns `401` with the generic message; empty username/password
    returns `400`.
  - `PatientsController`: a request to `GET /api/patients` with no
    `Authorization` header returns `401`. (Note for the implementer:
    once `[Authorize]` is added, any *existing* Patients controller
    test that was written before auth existed must be updated to
    attach a valid token, or it will start failing with `401`.)
- No further integration/API-level tests in this basic scope — Swagger
  covers manual end-to-end verification of the Api layer.

## Frontend (`frontend/`)

Vite + React + TypeScript, routed with `react-router-dom`.

- **Pages:** `LoginPage`, `PatientListPage`, `RegisterPatientPage`,
  `PatientDetailPage`. The three patient pages are wrapped in a
  `RequireAuth` route component that redirects to `/login` if no token
  is stored.
- **`AuthContext`:** holds the JWT in React state, mirrored to
  `localStorage` so a page refresh doesn't log the user out. Exposes
  `login(username, password)` (calls the API, stores the token on
  success, throws on failure) and `logout()` (clears state +
  `localStorage`, redirects to `/login`).
- **Api client:** a thin `fetch` wrapper that attaches
  `Authorization: Bearer <token>` to every patient request, and
  includes a **global 401 interceptor**: any response with status 401
  (expired/invalid token, not just a failed login) clears the stored
  token and redirects to `/login`. This is what makes "session
  expires mid-use" a single, consistent, testable behavior rather than
  something each page would otherwise have to handle ad hoc — load-
  bearing for the 5-minute token expiry mentioned above actually being
  verifiable end-to-end.
- **Login form:** client-side required-field validation blocks an
  empty submit before any network call, with per-field inline error
  text. On a `401` from the API, shows `"Invalid username or password"`
  in an element with `data-testid="login-error"` (a stable hook for
  Playwright, rather than matching on message text that could change).
- **Invalid-login scenarios explicitly in scope:** wrong username,
  wrong password, empty username, empty password. (Explicitly out of
  scope: case-sensitivity rules, whitespace trimming — standard
  case-sensitive exact match is used, no special-casing either way.)

**Testing:**
- Vitest + React Testing Library: component tests for the login form —
  renders required-field errors when submitted empty, calls `login()`
  with the entered values on submit, renders the `data-testid`
  error element on a thrown/rejected `login()` call.
- Playwright E2E (against the real running Api + frontend):
  1. Valid login (`tonyl` / `register`) → redirected to `/patients`.
  2. Wrong username → `data-testid="login-error"` shown, stays on
     `/login`.
  3. Wrong password → same.
  4. Empty username or password → inline validation shown, no network
     request made (asserted via a route intercept).
  5. Visiting `/patients` directly while logged out → redirected to
     `/login`.
  6. Token expires while on `/patients` (test issues/uses a
     near-expiry token, or waits out the 5-minute expiry) → next
     request triggers the global 401 interceptor, redirected to
     `/login`.

## Out of scope (explicitly)

- Editing or deactivating patients
- Production-grade migration/deployment pipeline, production-grade
  secret storage (a real deployment would use a secret manager /
  Key Vault, not `appsettings.Development.json`)
- Multi-user accounts, password hashing/storage, registration of new
  login credentials — there is exactly one hardcoded credential pair
- Refresh tokens / "remember me" — a 5-minute JWT with no refresh flow
  is the entire session model
- Duplicate-patient detection — two patients can legitimately share a
  name and date of birth; no uniqueness check is intentional, not an
  oversight
