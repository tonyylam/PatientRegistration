# Patient Registration Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a patient registration web app — a .NET 8 DDD backend (register/list/view patients) behind a hardcoded-credential JWT login, with a React+TypeScript frontend — with automated tests at the unit, API, component, and E2E layers.

**Architecture:** Four backend projects enforcing a one-way dependency chain (Api → Application → Domain; Infrastructure → Domain, injected into Api at startup only). The `Patient` aggregate validates its own invariants through a static factory and three `record` value objects, so no invalid `Patient` can exist in memory. Auth lives entirely in the Api layer (no domain concept of a user). The frontend is a separate Vite project that talks to the Api over HTTP only, with a single `fetch` wrapper that owns token attachment and global 401 handling.

**Tech Stack:** .NET 8 (SDK 8.0.406 confirmed installed), EF Core 8 + SQLite, ASP.NET Core Web API, `Microsoft.AspNetCore.Authentication.JwtBearer`, Swashbuckle, xUnit + `WebApplicationFactory`; React 18 + TypeScript + Vite, `react-router-dom`, Vitest + React Testing Library, Playwright. Node v26.3.0 / npm 11.16.0 confirmed installed.

**Spec:** `docs/superpowers/specs/2026-10-23-patient-registration-design.md` (committed, `f30ad9a`)

## Global Constraints

These apply to every task. Values are copied verbatim from the spec — do not substitute your own.

- **Target framework `net8.0` and EF Core 8.0.x everywhere.** Required, not preferred: EF Core's `DateOnly` → SQLite mapping only exists from EF Core 8 onward, and `Patient.DateOfBirth` is a `DateOnly`. An earlier version throws at model-build time.
- **Dependency direction is one-way:** Api → Application → Domain. Infrastructure → Domain. The Domain project has **zero** project references. Never add a reference from Domain or Application to Infrastructure or Api. (The one deliberate exception: the `Application.Tests` *test* project references Infrastructure, because the EF Core round-trip test lives there — see Task 4.)
- **Auth never enters Domain or Application.** No `User` entity, no `ILoginHandler` in Application. Everything auth-related lives in `src/PatientRegistration.Api/`.
- **Hardcoded credentials:** username `tonyl`, password `register`. Read from configuration keys `Auth:Username` / `Auth:Password` — never as a literal in C# code.
- **Failed-login message is exactly `Invalid username or password`** — generic, never revealing which field was wrong.
- **JWT expiry is 5 minutes**, from config key `Jwt:ExpiryMinutes`.
- **`ClockSkew = TimeSpan.Zero`** must be set on the JWT bearer options. The ASP.NET Core default is a 5-minute clock skew, which would make a 5-minute token valid for ~10 minutes and silently break every expiry test.
- **The JWT signing key is never committed.** `Jwt:Key`, `Auth:Username`, and `Auth:Password` live in `appsettings.Development.json`, which is gitignored; a committed `appsettings.Development.json.example` documents the keys with a placeholder signing key.
- **CORS allowed origin is `http://localhost:5173`** (the Vite dev server).
- **Domain validation is fail-fast:** the first violated invariant throws `DomainValidationException` immediately. Do not collect multiple errors.
- **All API error bodies are ASP.NET Core `ProblemDetails`** — never a bespoke JSON envelope.
- **`CancellationToken` is threaded unbroken** controller → handler → repository. No method in the chain may hardcode `CancellationToken.None`.
- **The login error element must carry `data-testid="login-error"`** so Playwright asserts on a stable hook rather than message text.
- Work from the repo root `C:\Users\tonyy\OneDrive\Documents\GitHub\PatientRegistration` unless a step says otherwise. Commands are written for PowerShell.

---

## File Structure

Backend — flat file layout inside each project (these are small projects; folder nesting would only add namespace noise). Namespace matches the project name, except Api controllers.

| File | Responsibility |
|---|---|
| `src/PatientRegistration.Domain/DomainValidationException.cs` | The single exception type the domain throws on an invariant violation |
| `src/PatientRegistration.Domain/Sex.cs` | `Sex` enum |
| `src/PatientRegistration.Domain/PatientName.cs` | Value object: first + last name, both required |
| `src/PatientRegistration.Domain/ContactInfo.cs` | Value object: optional phone + optional email, at least one required |
| `src/PatientRegistration.Domain/Address.cs` | Value object: street/city/state/postal, all required |
| `src/PatientRegistration.Domain/Patient.cs` | Aggregate root + `Patient.Register` factory |
| `src/PatientRegistration.Domain/IPatientRepository.cs` | Persistence port owned by the domain |
| `src/PatientRegistration.Application/RegisterPatientRequest.cs` | Flat inbound DTO |
| `src/PatientRegistration.Application/PatientResponse.cs` | Outbound DTO + mapping from `Patient` |
| `src/PatientRegistration.Application/RegisterPatientHandler.cs` | Register use case |
| `src/PatientRegistration.Application/GetPatientHandler.cs` | Get-one use case |
| `src/PatientRegistration.Application/ListPatientsHandler.cs` | List use case |
| `src/PatientRegistration.Infrastructure/PatientDbContext.cs` | EF Core model incl. owned-type mapping for the three value objects |
| `src/PatientRegistration.Infrastructure/PatientRepository.cs` | `IPatientRepository` over EF Core |
| `src/PatientRegistration.Infrastructure/PatientDbContextFactory.cs` | Design-time factory so `dotnet ef` needs no startup project |
| `src/PatientRegistration.Infrastructure/Migrations/*` | Generated `InitialCreate` migration |
| `src/PatientRegistration.Api/Program.cs` | All DI + middleware wiring |
| `src/PatientRegistration.Api/JwtOptions.cs` | Bound `Jwt:*` config |
| `src/PatientRegistration.Api/AuthCredentialsOptions.cs` | Bound `Auth:*` config |
| `src/PatientRegistration.Api/JwtTokenService.cs` | `IJwtTokenService` + JWT issuing |
| `src/PatientRegistration.Api/LoginRequest.cs` | Login DTO with `[Required]` validation |
| `src/PatientRegistration.Api/LoginResponse.cs` | `{ token }` |
| `src/PatientRegistration.Api/DomainExceptionHandler.cs` | Maps `DomainValidationException` → 400 `ProblemDetails` |
| `src/PatientRegistration.Api/Controllers/AuthController.cs` | `POST /api/auth/login` |
| `src/PatientRegistration.Api/Controllers/PatientsController.cs` | The three `[Authorize]`d patient endpoints |
| `src/PatientRegistration.Api/appsettings.json` | Committed, non-secret config |
| `src/PatientRegistration.Api/appsettings.Development.json` | **Gitignored** — secrets + credentials |
| `src/PatientRegistration.Api/appsettings.Development.json.example` | Committed template |

Tests:

| File | Responsibility |
|---|---|
| `tests/PatientRegistration.Domain.Tests/PatientNameTests.cs` | `PatientName` invariants |
| `tests/PatientRegistration.Domain.Tests/ContactInfoTests.cs` | `ContactInfo` invariants |
| `tests/PatientRegistration.Domain.Tests/AddressTests.cs` | `Address` invariants |
| `tests/PatientRegistration.Domain.Tests/PatientTests.cs` | `Patient.Register` invariants |
| `tests/PatientRegistration.Application.Tests/FakePatientRepository.cs` | In-memory `IPatientRepository` that records the `CancellationToken` it received |
| `tests/PatientRegistration.Application.Tests/PatientHandlerTests.cs` | All three handlers |
| `tests/PatientRegistration.Application.Tests/PatientRepositorySqliteTests.cs` | Real-SQLite owned-type round trip |
| `tests/PatientRegistration.Api.Tests/PatientRegistrationApiFactory.cs` | `WebApplicationFactory` with in-memory config + in-memory SQLite |
| `tests/PatientRegistration.Api.Tests/AuthControllerTests.cs` | Login success + the three failure shapes + token claims |
| `tests/PatientRegistration.Api.Tests/PatientsControllerTests.cs` | 401 without token, expired token, and the authorised happy/sad paths |

Frontend:

| File | Responsibility |
|---|---|
| `frontend/src/api/client.ts` | The only place `fetch` is called: base URL, token attachment, global 401 interceptor, `ProblemDetails` parsing |
| `frontend/src/api/auth.ts` | `requestToken` — the one call that opts out of the 401 interceptor |
| `frontend/src/api/patients.ts` | Patient types + list/get/register calls |
| `frontend/src/context/AuthContext.tsx` | Token state mirrored to `localStorage`, `login`/`logout`, registers the 401 handler |
| `frontend/src/components/RequireAuth.tsx` | Route guard |
| `frontend/src/pages/LoginPage.tsx` | Login form + client-side required-field validation |
| `frontend/src/pages/PatientListPage.tsx` | Table of patients, links to register + detail, logout |
| `frontend/src/pages/RegisterPatientPage.tsx` | Registration form |
| `frontend/src/pages/PatientDetailPage.tsx` | One patient's details |
| `frontend/src/App.tsx` | Route table |
| `frontend/src/pages/LoginPage.test.tsx` | Vitest + RTL component tests |
| `frontend/src/components/RequireAuth.test.tsx` | Vitest + RTL guard tests |
| `frontend/e2e/login.spec.ts` | E2E scenarios 1–4 |
| `frontend/e2e/session.spec.ts` | E2E scenarios 5–6 |

**Task ordering note:** Auth (Task 5) is built *before* `PatientsController` (Task 6), inverting the spec's narrative order on purpose. The spec warns that adding `[Authorize]` later breaks every pre-existing patient endpoint test; building auth first means those tests are written with tokens from the start and that churn never happens.

---

### Task 1: Solution scaffold + domain value objects

**Files:**
- Create: `.gitignore`, `PatientRegistration.sln`
- Create: `src/PatientRegistration.Domain/PatientRegistration.Domain.csproj`, `DomainValidationException.cs`, `Sex.cs`, `PatientName.cs`, `ContactInfo.cs`, `Address.cs`
- Create: `tests/PatientRegistration.Domain.Tests/PatientRegistration.Domain.Tests.csproj`, `PatientNameTests.cs`, `ContactInfoTests.cs`, `AddressTests.cs`

**Interfaces:**
- Consumes: nothing (first task)
- Produces: `PatientRegistration.Domain.DomainValidationException(string message)`; `enum Sex { Male, Female, Other, Unspecified }`; `sealed record PatientName(string FirstName, string LastName)` with `string FirstName { get; }`, `string LastName { get; }`; `sealed record ContactInfo(string? phoneNumber, string? email)` with `string? PhoneNumber { get; }`, `string? Email { get; }`; `sealed record Address(string street, string city, string state, string postalCode)` with `string Street { get; }`, `string City { get; }`, `string State { get; }`, `string PostalCode { get; }`. All three value-object constructors throw `DomainValidationException` on invalid input. All types are in namespace `PatientRegistration.Domain`.

- [ ] **Step 1: Scaffold the solution, the Domain project, and its test project**

```powershell
cd C:\Users\tonyy\OneDrive\Documents\GitHub\PatientRegistration
dotnet new gitignore
dotnet new sln -n PatientRegistration
dotnet new classlib -n PatientRegistration.Domain -o src/PatientRegistration.Domain -f net8.0
dotnet new xunit -n PatientRegistration.Domain.Tests -o tests/PatientRegistration.Domain.Tests -f net8.0
dotnet sln add src/PatientRegistration.Domain/PatientRegistration.Domain.csproj
dotnet sln add tests/PatientRegistration.Domain.Tests/PatientRegistration.Domain.Tests.csproj
dotnet add tests/PatientRegistration.Domain.Tests/PatientRegistration.Domain.Tests.csproj reference src/PatientRegistration.Domain/PatientRegistration.Domain.csproj
Remove-Item src/PatientRegistration.Domain/Class1.cs
Remove-Item tests/PatientRegistration.Domain.Tests/UnitTest1.cs
```

- [ ] **Step 2: Enable nullable reference types and implicit usings in the Domain project**

Open `src/PatientRegistration.Domain/PatientRegistration.Domain.csproj` and confirm the `<PropertyGroup>` contains these three lines (the `classlib` template for net8.0 adds them by default — add any that are missing):

```xml
<TargetFramework>net8.0</TargetFramework>
<ImplicitUsings>enable</ImplicitUsings>
<Nullable>enable</Nullable>
```

- [ ] **Step 3: Append the project's gitignore entries**

Append to `.gitignore` (the `dotnet new gitignore` template covers `bin/`, `obj/`, etc. — these are the project-specific additions):

```gitignore

# Patient Registration — app specific
appsettings.Development.json
*.db
*.db-shm
*.db-wal

# Frontend
node_modules/
frontend/dist/
frontend/playwright-report/
frontend/test-results/
frontend/.env.local
```

- [ ] **Step 4: Write the failing value-object tests**

Create `tests/PatientRegistration.Domain.Tests/PatientNameTests.cs`:

```csharp
using PatientRegistration.Domain;

namespace PatientRegistration.Domain.Tests;

public class PatientNameTests
{
    [Fact]
    public void Constructor_with_both_names_sets_properties()
    {
        var name = new PatientName("Ada", "Lovelace");

        Assert.Equal("Ada", name.FirstName);
        Assert.Equal("Lovelace", name.LastName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_rejects_missing_first_name(string? firstName)
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => new PatientName(firstName!, "Lovelace"));

        Assert.Equal("First name is required.", exception.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_rejects_missing_last_name(string? lastName)
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => new PatientName("Ada", lastName!));

        Assert.Equal("Last name is required.", exception.Message);
    }

    [Fact]
    public void Records_with_the_same_values_are_equal()
    {
        Assert.Equal(new PatientName("Ada", "Lovelace"), new PatientName("Ada", "Lovelace"));
    }
}
```

Create `tests/PatientRegistration.Domain.Tests/ContactInfoTests.cs`:

```csharp
using PatientRegistration.Domain;

namespace PatientRegistration.Domain.Tests;

public class ContactInfoTests
{
    [Fact]
    public void Phone_only_is_valid()
    {
        var contact = new ContactInfo("555-0100", null);

        Assert.Equal("555-0100", contact.PhoneNumber);
        Assert.Null(contact.Email);
    }

    [Fact]
    public void Email_only_is_valid()
    {
        var contact = new ContactInfo(null, "ada@example.com");

        Assert.Null(contact.PhoneNumber);
        Assert.Equal("ada@example.com", contact.Email);
    }

    [Fact]
    public void Blank_values_are_normalised_to_null()
    {
        var contact = new ContactInfo("   ", "ada@example.com");

        Assert.Null(contact.PhoneNumber);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", "")]
    [InlineData("   ", "   ")]
    public void Constructor_requires_at_least_one_contact_method(string? phone, string? email)
    {
        var exception = Assert.Throws<DomainValidationException>(() => new ContactInfo(phone, email));

        Assert.Equal(
            "At least one contact method (phone number or email) is required.",
            exception.Message);
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("missing@dot")]
    [InlineData("@example.com")]
    [InlineData("spaces in@example.com")]
    public void Constructor_rejects_malformed_email(string email)
    {
        var exception = Assert.Throws<DomainValidationException>(() => new ContactInfo(null, email));

        Assert.Equal("Email is not a valid email address.", exception.Message);
    }
}
```

Create `tests/PatientRegistration.Domain.Tests/AddressTests.cs`:

```csharp
using PatientRegistration.Domain;

namespace PatientRegistration.Domain.Tests;

public class AddressTests
{
    private static Address CreateValidAddress() => new("1 Main St", "Springfield", "IL", "62701");

    [Fact]
    public void Constructor_with_all_parts_sets_properties()
    {
        var address = CreateValidAddress();

        Assert.Equal("1 Main St", address.Street);
        Assert.Equal("Springfield", address.City);
        Assert.Equal("IL", address.State);
        Assert.Equal("62701", address.PostalCode);
    }

    [Fact]
    public void Constructor_rejects_missing_street()
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => new Address("  ", "Springfield", "IL", "62701"));

        Assert.Equal("Street is required.", exception.Message);
    }

    [Fact]
    public void Constructor_rejects_missing_city()
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => new Address("1 Main St", "", "IL", "62701"));

        Assert.Equal("City is required.", exception.Message);
    }

    [Fact]
    public void Constructor_rejects_missing_state()
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => new Address("1 Main St", "Springfield", null!, "62701"));

        Assert.Equal("State is required.", exception.Message);
    }

    [Fact]
    public void Constructor_rejects_missing_postal_code()
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => new Address("1 Main St", "Springfield", "IL", ""));

        Assert.Equal("Postal code is required.", exception.Message);
    }
}
```

- [ ] **Step 5: Run the tests to verify they fail**

```powershell
dotnet test tests/PatientRegistration.Domain.Tests/PatientRegistration.Domain.Tests.csproj
```

Expected: compile failure — `PatientName`, `ContactInfo`, `Address`, and `DomainValidationException` do not exist yet.

- [ ] **Step 6: Implement the exception, the enum, and the three value objects**

Create `src/PatientRegistration.Domain/DomainValidationException.cs`:

```csharp
namespace PatientRegistration.Domain;

/// <summary>
/// Thrown when a domain invariant is violated. Validation is fail-fast: the first
/// violated invariant throws, rather than collecting every violation.
/// </summary>
public sealed class DomainValidationException : Exception
{
    public DomainValidationException(string message) : base(message)
    {
    }
}
```

Create `src/PatientRegistration.Domain/Sex.cs`:

```csharp
namespace PatientRegistration.Domain;

public enum Sex
{
    Male,
    Female,
    Other,
    Unspecified,
}
```

Create `src/PatientRegistration.Domain/PatientName.cs`:

```csharp
namespace PatientRegistration.Domain;

public sealed record PatientName
{
    public PatientName(string firstName, string lastName)
    {
        if (string.IsNullOrWhiteSpace(firstName))
        {
            throw new DomainValidationException("First name is required.");
        }

        if (string.IsNullOrWhiteSpace(lastName))
        {
            throw new DomainValidationException("Last name is required.");
        }

        FirstName = firstName;
        LastName = lastName;
    }

    public string FirstName { get; }

    public string LastName { get; }
}
```

Create `src/PatientRegistration.Domain/ContactInfo.cs`:

```csharp
using System.Text.RegularExpressions;

namespace PatientRegistration.Domain;

public sealed record ContactInfo
{
    // Deliberately a loose "looks like an email" check, not RFC 5322. A stricter
    // regex buys nothing here and makes tests brittle.
    private static readonly Regex EmailPattern =
        new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    public ContactInfo(string? phoneNumber, string? email)
    {
        var hasPhone = !string.IsNullOrWhiteSpace(phoneNumber);
        var hasEmail = !string.IsNullOrWhiteSpace(email);

        if (!hasPhone && !hasEmail)
        {
            throw new DomainValidationException(
                "At least one contact method (phone number or email) is required.");
        }

        if (hasEmail && !EmailPattern.IsMatch(email!))
        {
            throw new DomainValidationException("Email is not a valid email address.");
        }

        PhoneNumber = hasPhone ? phoneNumber : null;
        Email = hasEmail ? email : null;
    }

    public string? PhoneNumber { get; }

    public string? Email { get; }
}
```

Create `src/PatientRegistration.Domain/Address.cs`:

```csharp
namespace PatientRegistration.Domain;

public sealed record Address
{
    public Address(string street, string city, string state, string postalCode)
    {
        if (string.IsNullOrWhiteSpace(street))
        {
            throw new DomainValidationException("Street is required.");
        }

        if (string.IsNullOrWhiteSpace(city))
        {
            throw new DomainValidationException("City is required.");
        }

        if (string.IsNullOrWhiteSpace(state))
        {
            throw new DomainValidationException("State is required.");
        }

        if (string.IsNullOrWhiteSpace(postalCode))
        {
            throw new DomainValidationException("Postal code is required.");
        }

        Street = street;
        City = city;
        State = state;
        PostalCode = postalCode;
    }

    public string Street { get; }

    public string City { get; }

    public string State { get; }

    public string PostalCode { get; }
}
```

- [ ] **Step 7: Run the tests to verify they pass**

```powershell
dotnet test tests/PatientRegistration.Domain.Tests/PatientRegistration.Domain.Tests.csproj
```

Expected: PASS — all tests green.

- [ ] **Step 8: Commit**

```powershell
git add .
git commit -m "feat: scaffold solution and add domain value objects"
```

---

### Task 2: `Patient` aggregate root and repository port

**Files:**
- Create: `src/PatientRegistration.Domain/Patient.cs`, `src/PatientRegistration.Domain/IPatientRepository.cs`
- Test: `tests/PatientRegistration.Domain.Tests/PatientTests.cs`

**Interfaces:**
- Consumes: `PatientName`, `ContactInfo`, `Address`, `Sex`, `DomainValidationException` (Task 1)
- Produces:
  - `sealed class Patient` with `Guid Id { get; private set; }`, `PatientName Name { get; private set; }`, `DateOnly DateOfBirth { get; private set; }`, `Sex Sex { get; private set; }`, `ContactInfo Contact { get; private set; }`, `Address Address { get; private set; }`, a private parameterless constructor for EF Core, and the static factory `Patient Register(PatientName name, DateOnly dateOfBirth, Sex sex, ContactInfo contact, Address address)`.
  - `interface IPatientRepository` with `Task AddAsync(Patient patient, CancellationToken ct)`, `Task<Patient?> GetByIdAsync(Guid id, CancellationToken ct)`, `Task<IReadOnlyList<Patient>> ListAsync(CancellationToken ct)`.

- [ ] **Step 1: Write the failing aggregate tests**

Create `tests/PatientRegistration.Domain.Tests/PatientTests.cs`:

```csharp
using PatientRegistration.Domain;

namespace PatientRegistration.Domain.Tests;

public class PatientTests
{
    private static readonly PatientName ValidName = new("Ada", "Lovelace");
    private static readonly ContactInfo ValidContact = new("555-0100", "ada@example.com");
    private static readonly Address ValidAddress = new("1 Main St", "Springfield", "IL", "62701");
    private static readonly DateOnly ValidDateOfBirth = new(1815, 12, 10);

    [Fact]
    public void Register_sets_every_property_and_assigns_an_id()
    {
        var patient = Patient.Register(ValidName, ValidDateOfBirth, Sex.Female, ValidContact, ValidAddress);

        Assert.NotEqual(Guid.Empty, patient.Id);
        Assert.Equal(ValidName, patient.Name);
        Assert.Equal(ValidDateOfBirth, patient.DateOfBirth);
        Assert.Equal(Sex.Female, patient.Sex);
        Assert.Equal(ValidContact, patient.Contact);
        Assert.Equal(ValidAddress, patient.Address);
    }

    [Fact]
    public void Register_assigns_a_distinct_id_per_patient()
    {
        var first = Patient.Register(ValidName, ValidDateOfBirth, Sex.Female, ValidContact, ValidAddress);
        var second = Patient.Register(ValidName, ValidDateOfBirth, Sex.Female, ValidContact, ValidAddress);

        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void Register_allows_a_date_of_birth_of_today()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var patient = Patient.Register(ValidName, today, Sex.Unspecified, ValidContact, ValidAddress);

        Assert.Equal(today, patient.DateOfBirth);
    }

    [Fact]
    public void Register_rejects_a_date_of_birth_in_the_future()
    {
        var tomorrow = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);

        var exception = Assert.Throws<DomainValidationException>(
            () => Patient.Register(ValidName, tomorrow, Sex.Female, ValidContact, ValidAddress));

        Assert.Equal("Date of birth cannot be in the future.", exception.Message);
    }

    [Fact]
    public void Register_rejects_a_missing_name()
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => Patient.Register(null!, ValidDateOfBirth, Sex.Female, ValidContact, ValidAddress));

        Assert.Equal("Name is required.", exception.Message);
    }

    [Fact]
    public void Register_rejects_missing_contact_information()
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => Patient.Register(ValidName, ValidDateOfBirth, Sex.Female, null!, ValidAddress));

        Assert.Equal("Contact information is required.", exception.Message);
    }

    [Fact]
    public void Register_rejects_a_missing_address()
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => Patient.Register(ValidName, ValidDateOfBirth, Sex.Female, ValidContact, null!));

        Assert.Equal("Address is required.", exception.Message);
    }
}
```

- [ ] **Step 2: Run the tests to verify they fail**

```powershell
dotnet test tests/PatientRegistration.Domain.Tests/PatientRegistration.Domain.Tests.csproj --filter "FullyQualifiedName~PatientTests"
```

Expected: compile failure — `Patient` does not exist yet.

- [ ] **Step 3: Implement the aggregate root**

Create `src/PatientRegistration.Domain/Patient.cs`:

```csharp
namespace PatientRegistration.Domain;

public sealed class Patient
{
    // Required by EF Core for materialisation. The null-forgiving initialisers are safe
    // because EF always populates these immediately after construction, and the only
    // other way to obtain a Patient is Register(), which validates everything.
    private Patient()
    {
        Name = null!;
        Contact = null!;
        Address = null!;
    }

    private Patient(
        Guid id,
        PatientName name,
        DateOnly dateOfBirth,
        Sex sex,
        ContactInfo contact,
        Address address)
    {
        Id = id;
        Name = name;
        DateOfBirth = dateOfBirth;
        Sex = sex;
        Contact = contact;
        Address = address;
    }

    public Guid Id { get; private set; }

    public PatientName Name { get; private set; }

    public DateOnly DateOfBirth { get; private set; }

    public Sex Sex { get; private set; }

    public ContactInfo Contact { get; private set; }

    public Address Address { get; private set; }

    /// <summary>
    /// The only public way to create a Patient. Validates every invariant fail-fast,
    /// so an invalid Patient cannot exist in memory.
    /// </summary>
    public static Patient Register(
        PatientName name,
        DateOnly dateOfBirth,
        Sex sex,
        ContactInfo contact,
        Address address)
    {
        if (name is null)
        {
            throw new DomainValidationException("Name is required.");
        }

        if (contact is null)
        {
            throw new DomainValidationException("Contact information is required.");
        }

        if (address is null)
        {
            throw new DomainValidationException("Address is required.");
        }

        if (dateOfBirth > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            throw new DomainValidationException("Date of birth cannot be in the future.");
        }

        return new Patient(Guid.NewGuid(), name, dateOfBirth, sex, contact, address);
    }
}
```

- [ ] **Step 4: Implement the repository port**

Create `src/PatientRegistration.Domain/IPatientRepository.cs`:

```csharp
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
```

- [ ] **Step 5: Run the tests to verify they pass**

```powershell
dotnet test tests/PatientRegistration.Domain.Tests/PatientRegistration.Domain.Tests.csproj
```

Expected: PASS — all Task 1 and Task 2 tests green.

- [ ] **Step 6: Commit**

```powershell
git add .
git commit -m "feat: add Patient aggregate root and repository port"
```

---

### Task 3: Application layer use-case handlers

**Files:**
- Create: `src/PatientRegistration.Application/PatientRegistration.Application.csproj`, `RegisterPatientRequest.cs`, `PatientResponse.cs`, `RegisterPatientHandler.cs`, `GetPatientHandler.cs`, `ListPatientsHandler.cs`
- Create: `tests/PatientRegistration.Application.Tests/PatientRegistration.Application.Tests.csproj`, `FakePatientRepository.cs`, `PatientHandlerTests.cs`

**Interfaces:**
- Consumes: `Patient`, `PatientName`, `ContactInfo`, `Address`, `Sex`, `IPatientRepository`, `DomainValidationException` (Tasks 1–2)
- Produces, all in namespace `PatientRegistration.Application`:
  - `sealed record RegisterPatientRequest(string FirstName, string LastName, DateOnly DateOfBirth, Sex Sex, string? PhoneNumber, string? Email, string Street, string City, string State, string PostalCode)`
  - `sealed record PatientResponse(Guid Id, string FirstName, string LastName, DateOnly DateOfBirth, string Sex, string? PhoneNumber, string? Email, string Street, string City, string State, string PostalCode)` with `static PatientResponse FromPatient(Patient patient)`
  - `sealed class RegisterPatientHandler(IPatientRepository repository)` with `Task<PatientResponse> HandleAsync(RegisterPatientRequest request, CancellationToken ct)`
  - `sealed class GetPatientHandler(IPatientRepository repository)` with `Task<PatientResponse?> HandleAsync(Guid id, CancellationToken ct)`
  - `sealed class ListPatientsHandler(IPatientRepository repository)` with `Task<IReadOnlyList<PatientResponse>> HandleAsync(CancellationToken ct)`

  Note `PatientResponse.Sex` is a `string` (the enum name), not the enum — the frontend consumes a plain string.

- [ ] **Step 1: Scaffold the Application project and its test project**

```powershell
cd C:\Users\tonyy\OneDrive\Documents\GitHub\PatientRegistration
dotnet new classlib -n PatientRegistration.Application -o src/PatientRegistration.Application -f net8.0
dotnet new xunit -n PatientRegistration.Application.Tests -o tests/PatientRegistration.Application.Tests -f net8.0
dotnet sln add src/PatientRegistration.Application/PatientRegistration.Application.csproj
dotnet sln add tests/PatientRegistration.Application.Tests/PatientRegistration.Application.Tests.csproj
dotnet add src/PatientRegistration.Application/PatientRegistration.Application.csproj reference src/PatientRegistration.Domain/PatientRegistration.Domain.csproj
dotnet add tests/PatientRegistration.Application.Tests/PatientRegistration.Application.Tests.csproj reference src/PatientRegistration.Application/PatientRegistration.Application.csproj
Remove-Item src/PatientRegistration.Application/Class1.cs
Remove-Item tests/PatientRegistration.Application.Tests/UnitTest1.cs
```

- [ ] **Step 2: Write the failing handler tests**

Create `tests/PatientRegistration.Application.Tests/FakePatientRepository.cs`:

```csharp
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
```

Create `tests/PatientRegistration.Application.Tests/PatientHandlerTests.cs`:

```csharp
using PatientRegistration.Domain;

namespace PatientRegistration.Application.Tests;

public class PatientHandlerTests
{
    private static RegisterPatientRequest ValidRequest() => new(
        FirstName: "Ada",
        LastName: "Lovelace",
        DateOfBirth: new DateOnly(1815, 12, 10),
        Sex: Sex.Female,
        PhoneNumber: "555-0100",
        Email: "ada@example.com",
        Street: "1 Main St",
        City: "Springfield",
        State: "IL",
        PostalCode: "62701");

    [Fact]
    public async Task Register_returns_a_response_describing_the_new_patient()
    {
        var repository = new FakePatientRepository();
        var handler = new RegisterPatientHandler(repository);

        var response = await handler.HandleAsync(ValidRequest(), CancellationToken.None);

        Assert.NotEqual(Guid.Empty, response.Id);
        Assert.Equal("Ada", response.FirstName);
        Assert.Equal("Lovelace", response.LastName);
        Assert.Equal(new DateOnly(1815, 12, 10), response.DateOfBirth);
        Assert.Equal("Female", response.Sex);
        Assert.Equal("555-0100", response.PhoneNumber);
        Assert.Equal("ada@example.com", response.Email);
        Assert.Equal("1 Main St", response.Street);
        Assert.Equal("Springfield", response.City);
        Assert.Equal("IL", response.State);
        Assert.Equal("62701", response.PostalCode);
    }

    [Fact]
    public async Task Register_then_get_round_trips_the_patient()
    {
        var repository = new FakePatientRepository();
        var registered = await new RegisterPatientHandler(repository)
            .HandleAsync(ValidRequest(), CancellationToken.None);

        var fetched = await new GetPatientHandler(repository)
            .HandleAsync(registered.Id, CancellationToken.None);

        Assert.NotNull(fetched);
        Assert.Equal(registered, fetched);
    }

    [Fact]
    public async Task Get_returns_null_for_an_unknown_id()
    {
        var repository = new FakePatientRepository();

        var fetched = await new GetPatientHandler(repository)
            .HandleAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(fetched);
    }

    [Fact]
    public async Task List_returns_every_registered_patient()
    {
        var repository = new FakePatientRepository();
        var registerHandler = new RegisterPatientHandler(repository);
        await registerHandler.HandleAsync(ValidRequest(), CancellationToken.None);
        await registerHandler.HandleAsync(
            ValidRequest() with { FirstName = "Grace", LastName = "Hopper" },
            CancellationToken.None);

        var patients = await new ListPatientsHandler(repository).HandleAsync(CancellationToken.None);

        Assert.Equal(2, patients.Count);
        Assert.Contains(patients, p => p.FirstName == "Ada");
        Assert.Contains(patients, p => p.FirstName == "Grace");
    }

    [Fact]
    public async Task List_returns_an_empty_collection_when_nothing_is_registered()
    {
        var patients = await new ListPatientsHandler(new FakePatientRepository())
            .HandleAsync(CancellationToken.None);

        Assert.Empty(patients);
    }

    [Fact]
    public async Task Register_surfaces_domain_validation_failures()
    {
        var repository = new FakePatientRepository();
        var handler = new RegisterPatientHandler(repository);
        var futureDateOfBirth = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);

        var exception = await Assert.ThrowsAsync<DomainValidationException>(
            () => handler.HandleAsync(
                ValidRequest() with { DateOfBirth = futureDateOfBirth },
                CancellationToken.None));

        Assert.Equal("Date of birth cannot be in the future.", exception.Message);
    }

    [Fact]
    public async Task Register_does_not_persist_an_invalid_patient()
    {
        var repository = new FakePatientRepository();
        var handler = new RegisterPatientHandler(repository);

        await Assert.ThrowsAsync<DomainValidationException>(
            () => handler.HandleAsync(
                ValidRequest() with { PhoneNumber = null, Email = null },
                CancellationToken.None));

        var patients = await new ListPatientsHandler(repository).HandleAsync(CancellationToken.None);
        Assert.Empty(patients);
    }

    [Fact]
    public async Task Handlers_forward_the_cancellation_token_to_the_repository()
    {
        var repository = new FakePatientRepository();
        using var cts = new CancellationTokenSource();

        await new RegisterPatientHandler(repository).HandleAsync(ValidRequest(), cts.Token);

        Assert.Equal(cts.Token, repository.LastTokenReceived);
    }
}
```

- [ ] **Step 3: Run the tests to verify they fail**

```powershell
dotnet test tests/PatientRegistration.Application.Tests/PatientRegistration.Application.Tests.csproj
```

Expected: compile failure — the handlers and DTOs do not exist yet.

- [ ] **Step 4: Implement the DTOs**

Create `src/PatientRegistration.Application/RegisterPatientRequest.cs`:

```csharp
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
```

Create `src/PatientRegistration.Application/PatientResponse.cs`:

```csharp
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
        PhoneNumber: patient.Contact.PhoneNumber,
        Email: patient.Contact.Email,
        Street: patient.Address.Street,
        City: patient.Address.City,
        State: patient.Address.State,
        PostalCode: patient.Address.PostalCode);
}
```

- [ ] **Step 5: Implement the three handlers**

Create `src/PatientRegistration.Application/RegisterPatientHandler.cs`:

```csharp
using PatientRegistration.Domain;

namespace PatientRegistration.Application;

public sealed class RegisterPatientHandler(IPatientRepository repository)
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
            new Address(request.Street, request.City, request.State, request.PostalCode));

        await repository.AddAsync(patient, ct);

        return PatientResponse.FromPatient(patient);
    }
}
```

Create `src/PatientRegistration.Application/GetPatientHandler.cs`:

```csharp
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
```

Create `src/PatientRegistration.Application/ListPatientsHandler.cs`:

```csharp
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
```

- [ ] **Step 6: Run the tests to verify they pass**

```powershell
dotnet test tests/PatientRegistration.Application.Tests/PatientRegistration.Application.Tests.csproj
```

Expected: PASS.

- [ ] **Step 7: Commit**

```powershell
git add .
git commit -m "feat: add application layer use-case handlers"
```

---

### Task 4: Infrastructure — EF Core SQLite persistence

**Files:**
- Create: `src/PatientRegistration.Infrastructure/PatientRegistration.Infrastructure.csproj`, `PatientDbContext.cs`, `PatientRepository.cs`, `PatientDbContextFactory.cs`
- Create (generated): `src/PatientRegistration.Infrastructure/Migrations/*`
- Test: `tests/PatientRegistration.Application.Tests/PatientRepositorySqliteTests.cs`

**Interfaces:**
- Consumes: `Patient`, `PatientName`, `ContactInfo`, `Address`, `Sex`, `IPatientRepository` (Tasks 1–2)
- Produces, in namespace `PatientRegistration.Infrastructure`:
  - `sealed class PatientDbContext(DbContextOptions<PatientDbContext> options) : DbContext` exposing `DbSet<Patient> Patients`
  - `sealed class PatientRepository(PatientDbContext dbContext) : IPatientRepository`
  - `sealed class PatientDbContextFactory : IDesignTimeDbContextFactory<PatientDbContext>` (used only by `dotnet ef`)

**Why the integration test lives in `Application.Tests`:** the spec's solution layout lists exactly three test projects, so rather than add a fourth, this test lives in `Application.Tests`, which gains a project reference to Infrastructure. That reference is a test-only concession and must never be mirrored in `src/PatientRegistration.Application`.

- [ ] **Step 1: Scaffold the Infrastructure project and wire up references and packages**

```powershell
cd C:\Users\tonyy\OneDrive\Documents\GitHub\PatientRegistration
dotnet new classlib -n PatientRegistration.Infrastructure -o src/PatientRegistration.Infrastructure -f net8.0
dotnet sln add src/PatientRegistration.Infrastructure/PatientRegistration.Infrastructure.csproj
dotnet add src/PatientRegistration.Infrastructure/PatientRegistration.Infrastructure.csproj reference src/PatientRegistration.Domain/PatientRegistration.Domain.csproj
dotnet add src/PatientRegistration.Infrastructure/PatientRegistration.Infrastructure.csproj package Microsoft.EntityFrameworkCore.Sqlite --version 8.0.11
dotnet add src/PatientRegistration.Infrastructure/PatientRegistration.Infrastructure.csproj package Microsoft.EntityFrameworkCore.Design --version 8.0.11
Remove-Item src/PatientRegistration.Infrastructure/Class1.cs

# Test project needs Infrastructure + the SQLite provider to open an in-memory connection
dotnet add tests/PatientRegistration.Application.Tests/PatientRegistration.Application.Tests.csproj reference src/PatientRegistration.Infrastructure/PatientRegistration.Infrastructure.csproj

# EF Core CLI is not installed on this machine (verified) — install it globally, pinned to 8.x
dotnet tool install --global dotnet-ef --version 8.0.11
```

If `dotnet tool install` reports the tool is already installed, run `dotnet tool update --global dotnet-ef --version 8.0.11` instead. Then confirm:

```powershell
dotnet ef --version
```

Expected: a version starting with `8.0`.

- [ ] **Step 2: Write the failing SQLite round-trip test**

Create `tests/PatientRegistration.Application.Tests/PatientRepositorySqliteTests.cs`:

```csharp
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PatientRegistration.Domain;
using PatientRegistration.Infrastructure;

namespace PatientRegistration.Application.Tests;

/// <summary>
/// The only test that exercises EF Core's owned-type-to-SQLite column mapping. The
/// Domain and Application tests never touch EF Core, so without this the riskiest part
/// of the stack would have no automated coverage.
///
/// Uses a real SQLite in-memory database. The SqliteConnection is held open for the
/// lifetime of the test because a ":memory:" database is destroyed when its last
/// connection closes.
/// </summary>
public sealed class PatientRepositorySqliteTests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private PatientDbContext _writeContext = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        await _connection.OpenAsync();

        _writeContext = CreateContext();
        await _writeContext.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await _writeContext.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private PatientDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<PatientDbContext>().UseSqlite(_connection).Options);

    [Fact]
    public async Task Add_then_get_round_trips_every_value_object()
    {
        var patient = Patient.Register(
            new PatientName("Ada", "Lovelace"),
            new DateOnly(1815, 12, 10),
            Sex.Female,
            new ContactInfo("555-0100", "ada@example.com"),
            new Address("1 Main St", "Springfield", "IL", "62701"));

        await new PatientRepository(_writeContext).AddAsync(patient, CancellationToken.None);

        // Read through a SECOND context so the assertion cannot be satisfied by EF Core's
        // identity map returning the same in-memory instance we just saved.
        await using var readContext = CreateContext();
        var reloaded = await new PatientRepository(readContext)
            .GetByIdAsync(patient.Id, CancellationToken.None);

        Assert.NotNull(reloaded);
        Assert.Equal(patient.Id, reloaded.Id);
        Assert.Equal(new PatientName("Ada", "Lovelace"), reloaded.Name);
        Assert.Equal(new DateOnly(1815, 12, 10), reloaded.DateOfBirth);
        Assert.Equal(Sex.Female, reloaded.Sex);
        Assert.Equal(new ContactInfo("555-0100", "ada@example.com"), reloaded.Contact);
        Assert.Equal(new Address("1 Main St", "Springfield", "IL", "62701"), reloaded.Address);
    }

    [Fact]
    public async Task Round_trips_a_patient_whose_email_is_null()
    {
        var patient = Patient.Register(
            new PatientName("Grace", "Hopper"),
            new DateOnly(1906, 12, 9),
            Sex.Female,
            new ContactInfo("555-0199", null),
            new Address("2 Oak Ave", "Arlington", "VA", "22201"));

        await new PatientRepository(_writeContext).AddAsync(patient, CancellationToken.None);

        await using var readContext = CreateContext();
        var reloaded = await new PatientRepository(readContext)
            .GetByIdAsync(patient.Id, CancellationToken.None);

        Assert.NotNull(reloaded);
        Assert.Equal("555-0199", reloaded.Contact.PhoneNumber);
        Assert.Null(reloaded.Contact.Email);
    }

    [Fact]
    public async Task Get_returns_null_for_an_unknown_id()
    {
        var reloaded = await new PatientRepository(_writeContext)
            .GetByIdAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(reloaded);
    }

    [Fact]
    public async Task List_returns_every_saved_patient()
    {
        var repository = new PatientRepository(_writeContext);
        await repository.AddAsync(
            Patient.Register(
                new PatientName("Ada", "Lovelace"),
                new DateOnly(1815, 12, 10),
                Sex.Female,
                new ContactInfo("555-0100", null),
                new Address("1 Main St", "Springfield", "IL", "62701")),
            CancellationToken.None);
        await repository.AddAsync(
            Patient.Register(
                new PatientName("Alan", "Turing"),
                new DateOnly(1912, 6, 23),
                Sex.Male,
                new ContactInfo(null, "alan@example.com"),
                new Address("3 Elm Rd", "Wilmslow", "CHS", "SK9")),
            CancellationToken.None);

        await using var readContext = CreateContext();
        var patients = await new PatientRepository(readContext).ListAsync(CancellationToken.None);

        Assert.Equal(2, patients.Count);
        Assert.Contains(patients, p => p.Name.LastName == "Lovelace");
        Assert.Contains(patients, p => p.Name.LastName == "Turing");
    }

    [Fact]
    public async Task Sex_is_persisted_as_its_name_not_its_numeric_value()
    {
        var patient = Patient.Register(
            new PatientName("Ada", "Lovelace"),
            new DateOnly(1815, 12, 10),
            Sex.Female,
            new ContactInfo("555-0100", null),
            new Address("1 Main St", "Springfield", "IL", "62701"));
        await new PatientRepository(_writeContext).AddAsync(patient, CancellationToken.None);

        await using var command = _connection.CreateCommand();
        command.CommandText = "SELECT Sex FROM Patients WHERE Id = $id";
        command.Parameters.AddWithValue("$id", patient.Id.ToString());
        var storedValue = (string?)await command.ExecuteScalarAsync();

        Assert.Equal("Female", storedValue);
    }
}
```

- [ ] **Step 3: Run the test to verify it fails**

```powershell
dotnet test tests/PatientRegistration.Application.Tests/PatientRegistration.Application.Tests.csproj --filter "FullyQualifiedName~PatientRepositorySqliteTests"
```

Expected: compile failure — `PatientDbContext` and `PatientRepository` do not exist yet.

- [ ] **Step 4: Implement the `DbContext` with owned-type mapping**

Create `src/PatientRegistration.Infrastructure/PatientDbContext.cs`:

```csharp
using Microsoft.EntityFrameworkCore;
using PatientRegistration.Domain;

namespace PatientRegistration.Infrastructure;

public sealed class PatientDbContext(DbContextOptions<PatientDbContext> options) : DbContext(options)
{
    public DbSet<Patient> Patients => Set<Patient>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        var patient = modelBuilder.Entity<Patient>();
        patient.ToTable("Patients");
        patient.HasKey(p => p.Id);

        // Store the enum name, not its ordinal: readable in the DB and resilient to
        // reordering the enum members later.
        patient.Property(p => p.Sex).HasConversion<string>().HasMaxLength(20).IsRequired();
        patient.Property(p => p.DateOfBirth).IsRequired();

        // The three value objects are owned types, so they become columns on the Patients
        // table rather than separate tables.
        patient.OwnsOne(p => p.Name, name =>
        {
            name.Property(n => n.FirstName).HasColumnName("FirstName").HasMaxLength(100).IsRequired();
            name.Property(n => n.LastName).HasColumnName("LastName").HasMaxLength(100).IsRequired();
        });
        patient.Navigation(p => p.Name).IsRequired();

        patient.OwnsOne(p => p.Contact, contact =>
        {
            contact.Property(c => c.PhoneNumber).HasColumnName("PhoneNumber").HasMaxLength(50);
            contact.Property(c => c.Email).HasColumnName("Email").HasMaxLength(256);
        });
        // Contact is deliberately NOT marked required at the EF level. Both of its columns
        // are nullable, and EF cannot express "at least one of these two is non-null"
        // without a check constraint; marking the navigation required while every column is
        // nullable makes EF unable to tell "no ContactInfo" from "ContactInfo with all-null
        // values". ContactInfo's own constructor already guarantees at least one is set, so
        // a row with both null cannot be written by this application.

        patient.OwnsOne(p => p.Address, address =>
        {
            address.Property(a => a.Street).HasColumnName("Street").HasMaxLength(200).IsRequired();
            address.Property(a => a.City).HasColumnName("City").HasMaxLength(100).IsRequired();
            address.Property(a => a.State).HasColumnName("State").HasMaxLength(100).IsRequired();
            address.Property(a => a.PostalCode).HasColumnName("PostalCode").HasMaxLength(20).IsRequired();
        });
        patient.Navigation(p => p.Address).IsRequired();
    }
}
```

- [ ] **Step 5: Implement the repository and the design-time factory**

Create `src/PatientRegistration.Infrastructure/PatientRepository.cs`:

```csharp
using Microsoft.EntityFrameworkCore;
using PatientRegistration.Domain;

namespace PatientRegistration.Infrastructure;

public sealed class PatientRepository(PatientDbContext dbContext) : IPatientRepository
{
    public async Task AddAsync(Patient patient, CancellationToken ct)
    {
        dbContext.Patients.Add(patient);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task<Patient?> GetByIdAsync(Guid id, CancellationToken ct) =>
        await dbContext.Patients.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<Patient>> ListAsync(CancellationToken ct) =>
        await dbContext.Patients
            .OrderBy(p => p.Name.LastName)
            .ThenBy(p => p.Name.FirstName)
            .ToListAsync(ct);
}
```

Create `src/PatientRegistration.Infrastructure/PatientDbContextFactory.cs`:

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PatientRegistration.Infrastructure;

/// <summary>
/// Used only by the `dotnet ef` CLI at design time, so migrations can be generated
/// without pointing the tool at the Api startup project. Never used at runtime — the Api
/// configures PatientDbContext through DI instead.
/// </summary>
public sealed class PatientDbContextFactory : IDesignTimeDbContextFactory<PatientDbContext>
{
    public PatientDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<PatientDbContext>()
            .UseSqlite("Data Source=patients-design-time.db")
            .Options);
}
```

- [ ] **Step 6: Run the test to verify it passes**

```powershell
dotnet test tests/PatientRegistration.Application.Tests/PatientRegistration.Application.Tests.csproj
```

Expected: PASS — including all five `PatientRepositorySqliteTests` cases.

- [ ] **Step 7: Generate the initial migration**

```powershell
dotnet ef migrations add InitialCreate --project src/PatientRegistration.Infrastructure --startup-project src/PatientRegistration.Infrastructure
```

Expected: a `Migrations/` folder appears in the Infrastructure project containing `*_InitialCreate.cs` and `PatientDbContextModelSnapshot.cs`.

- [ ] **Step 8: Verify the generated migration maps the value objects to flat columns**

Open the generated `src/PatientRegistration.Infrastructure/Migrations/*_InitialCreate.cs` and confirm the `Patients` table declares these columns: `Id`, `DateOfBirth`, `Sex`, `FirstName`, `LastName`, `PhoneNumber`, `Email`, `Street`, `City`, `State`, `PostalCode`. If you instead see extra tables (e.g. `PatientName`), the `OwnsOne` mapping is wrong — fix `PatientDbContext` and regenerate with `dotnet ef migrations remove --project src/PatientRegistration.Infrastructure --startup-project src/PatientRegistration.Infrastructure` followed by Step 7.

- [ ] **Step 9: Commit**

```powershell
git add .
git commit -m "feat: add EF Core SQLite persistence for patients"
```

---

### Task 5: Api project, JWT auth, and the login endpoint

**Files:**
- Create: `src/PatientRegistration.Api/PatientRegistration.Api.csproj`, `Program.cs`, `JwtOptions.cs`, `AuthCredentialsOptions.cs`, `JwtTokenService.cs`, `LoginRequest.cs`, `LoginResponse.cs`, `Controllers/AuthController.cs`, `appsettings.json`, `appsettings.Development.json`, `appsettings.Development.json.example`
- Create: `tests/PatientRegistration.Api.Tests/PatientRegistration.Api.Tests.csproj`, `PatientRegistrationApiFactory.cs`, `AuthControllerTests.cs`

**Interfaces:**
- Consumes: `PatientDbContext`, `PatientRepository` (Task 4); `IPatientRepository` (Task 2); the three handlers (Task 3)
- Produces:
  - `sealed class JwtOptions` with `const string SectionName = "Jwt"`, `string Key`, `string Issuer`, `string Audience`, `int ExpiryMinutes`
  - `sealed class AuthCredentialsOptions` with `const string SectionName = "Auth"`, `string Username`, `string Password`
  - `interface IJwtTokenService` with `string CreateToken(string username)`; `sealed class JwtTokenService : IJwtTokenService`
  - `sealed record LoginRequest` with `[Required] string Username`, `[Required] string Password`; `sealed record LoginResponse(string Token)`
  - `POST /api/auth/login`
  - `public partial class Program` (so `WebApplicationFactory<Program>` can reference it)
  - Namespace `PatientRegistration.Api` for everything except the controller, which is `PatientRegistration.Api.Controllers`.
  - The test factory `PatientRegistrationApiFactory` exposes `const string ValidUsername = "tonyl"`, `ValidPassword = "register"`, `JwtKey`, `JwtIssuer`, `JwtAudience`, and `HttpClient CreateClient()` — Task 6 reuses all of these.

- [ ] **Step 1: Scaffold the Api project and its test project**

```powershell
cd C:\Users\tonyy\OneDrive\Documents\GitHub\PatientRegistration
dotnet new webapi -n PatientRegistration.Api -o src/PatientRegistration.Api -f net8.0 --use-controllers
dotnet new xunit -n PatientRegistration.Api.Tests -o tests/PatientRegistration.Api.Tests -f net8.0
dotnet sln add src/PatientRegistration.Api/PatientRegistration.Api.csproj
dotnet sln add tests/PatientRegistration.Api.Tests/PatientRegistration.Api.Tests.csproj

dotnet add src/PatientRegistration.Api/PatientRegistration.Api.csproj reference src/PatientRegistration.Application/PatientRegistration.Application.csproj
dotnet add src/PatientRegistration.Api/PatientRegistration.Api.csproj reference src/PatientRegistration.Infrastructure/PatientRegistration.Infrastructure.csproj
dotnet add src/PatientRegistration.Api/PatientRegistration.Api.csproj package Microsoft.AspNetCore.Authentication.JwtBearer --version 8.0.11
dotnet add src/PatientRegistration.Api/PatientRegistration.Api.csproj package System.IdentityModel.Tokens.Jwt --version 8.1.2

dotnet add tests/PatientRegistration.Api.Tests/PatientRegistration.Api.Tests.csproj reference src/PatientRegistration.Api/PatientRegistration.Api.csproj
dotnet add tests/PatientRegistration.Api.Tests/PatientRegistration.Api.Tests.csproj package Microsoft.AspNetCore.Mvc.Testing --version 8.0.11
dotnet add tests/PatientRegistration.Api.Tests/PatientRegistration.Api.Tests.csproj package Microsoft.EntityFrameworkCore.Sqlite --version 8.0.11

Remove-Item src/PatientRegistration.Api/Controllers/WeatherForecastController.cs -ErrorAction SilentlyContinue
Remove-Item src/PatientRegistration.Api/WeatherForecast.cs -ErrorAction SilentlyContinue
Remove-Item tests/PatientRegistration.Api.Tests/UnitTest1.cs
```

The Api project references Infrastructure only so `Program.cs` can wire it into DI at startup — this is the one place that reference is allowed.

- [ ] **Step 2: Write the configuration files**

Replace `src/PatientRegistration.Api/appsettings.json` with (committed; contains no secrets):

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "ConnectionStrings": {
    "PatientDatabase": "Data Source=patients.db"
  },
  "Jwt": {
    "Issuer": "PatientRegistration.Api",
    "Audience": "PatientRegistration.Frontend",
    "ExpiryMinutes": 5
  },
  "Cors": {
    "AllowedOrigin": "http://localhost:5173"
  }
}
```

Create `src/PatientRegistration.Api/appsettings.Development.json.example` (committed template — note the signing key is a placeholder, never a real key):

```json
{
  "Jwt": {
    "Key": "REPLACE-ME-generate-your-own-key-of-at-least-32-characters"
  },
  "Auth": {
    "Username": "tonyl",
    "Password": "register"
  }
}
```

Create `src/PatientRegistration.Api/appsettings.Development.json` — this file is gitignored (Task 1, Step 3) and must never be committed. Generate a real signing key first:

```powershell
[Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
```

Then write the file, pasting the generated value as `Jwt:Key`:

```json
{
  "Jwt": {
    "Key": "<paste the generated base64 key here>"
  },
  "Auth": {
    "Username": "tonyl",
    "Password": "register"
  }
}
```

- [ ] **Step 3: Verify the secret file is actually ignored by git**

```powershell
git status --short
git check-ignore -v src/PatientRegistration.Api/appsettings.Development.json
```

Expected: `git status` does **not** list `appsettings.Development.json`, and `git check-ignore` prints the matching `.gitignore` rule. If it is not ignored, stop and fix `.gitignore` before continuing — committing the signing key is exactly what this task is designed to prevent.

- [ ] **Step 4: Write the failing auth tests**

Create `tests/PatientRegistration.Api.Tests/PatientRegistrationApiFactory.cs`:

```csharp
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using PatientRegistration.Infrastructure;

namespace PatientRegistration.Api.Tests;

/// <summary>
/// Boots the real Api in-process. Configuration is injected in memory rather than read
/// from appsettings.Development.json — that file is gitignored, so tests must never
/// depend on it existing.
/// </summary>
public sealed class PatientRegistrationApiFactory : WebApplicationFactory<Program>
{
    public const string ValidUsername = "tonyl";
    public const string ValidPassword = "register";

    // HS256 requires a key of at least 32 bytes; this one is test-only.
    public const string JwtKey = "integration-test-signing-key-32-bytes-min";
    public const string JwtIssuer = "PatientRegistration.Api";
    public const string JwtAudience = "PatientRegistration.Frontend";

    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Auth:Username"] = ValidUsername,
                ["Auth:Password"] = ValidPassword,
                ["Jwt:Key"] = JwtKey,
                ["Jwt:Issuer"] = JwtIssuer,
                ["Jwt:Audience"] = JwtAudience,
                ["Jwt:ExpiryMinutes"] = "5",
                ["Cors:AllowedOrigin"] = "http://localhost:5173",
            });
        });

        builder.ConfigureServices(services =>
        {
            // Swap the file-backed SQLite database for an in-memory one, kept open for the
            // lifetime of the factory so the database survives between requests.
            services.RemoveAll<DbContextOptions<PatientDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.RemoveAll<PatientDbContext>();

            _connection.Open();
            services.AddDbContext<PatientDbContext>(options => options.UseSqlite(_connection));

            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();
            scope.ServiceProvider.GetRequiredService<PatientDbContext>().Database.EnsureCreated();
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _connection.Dispose();
        }
    }
}
```

Create `tests/PatientRegistration.Api.Tests/AuthControllerTests.cs`:

```csharp
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;

namespace PatientRegistration.Api.Tests;

public sealed class AuthControllerTests : IClassFixture<PatientRegistrationApiFactory>
{
    private readonly PatientRegistrationApiFactory _factory;

    public AuthControllerTests(PatientRegistrationApiFactory factory) => _factory = factory;

    private sealed record LoginBody(string? username, string? password);

    private sealed record TokenBody(string Token);

    [Fact]
    public async Task Valid_credentials_return_a_token()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginBody(PatientRegistrationApiFactory.ValidUsername, PatientRegistrationApiFactory.ValidPassword));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<TokenBody>();
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body.Token));
    }

    [Fact]
    public async Task Issued_token_carries_the_expected_issuer_audience_subject_and_five_minute_expiry()
    {
        var client = _factory.CreateClient();
        var issuedAt = DateTime.UtcNow;

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginBody(PatientRegistrationApiFactory.ValidUsername, PatientRegistrationApiFactory.ValidPassword));
        var body = await response.Content.ReadFromJsonAsync<TokenBody>();

        var token = new JwtSecurityTokenHandler().ReadJwtToken(body!.Token);
        Assert.Equal(PatientRegistrationApiFactory.JwtIssuer, token.Issuer);
        Assert.Contains(PatientRegistrationApiFactory.JwtAudience, token.Audiences);
        Assert.Equal(
            PatientRegistrationApiFactory.ValidUsername,
            token.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Sub).Value);

        var expectedExpiry = issuedAt.AddMinutes(5);
        Assert.InRange(token.ValidTo, expectedExpiry.AddSeconds(-30), expectedExpiry.AddSeconds(30));
    }

    [Fact]
    public async Task Wrong_username_returns_401_with_a_generic_message()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginBody("wrong-user", PatientRegistrationApiFactory.ValidPassword));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var problem = await response.Content.ReadAsStringAsync();
        Assert.Contains("Invalid username or password", problem);
    }

    [Fact]
    public async Task Wrong_password_returns_401_with_a_generic_message()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginBody(PatientRegistrationApiFactory.ValidUsername, "wrong-password"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var problem = await response.Content.ReadAsStringAsync();
        Assert.Contains("Invalid username or password", problem);
    }

    [Fact]
    public async Task Failure_message_does_not_reveal_which_field_was_wrong()
    {
        var client = _factory.CreateClient();

        var wrongUser = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginBody("wrong-user", PatientRegistrationApiFactory.ValidPassword));
        var wrongPassword = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginBody(PatientRegistrationApiFactory.ValidUsername, "wrong-password"));

        Assert.Equal(
            await wrongUser.Content.ReadAsStringAsync(),
            await wrongPassword.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData(null, "register")]
    [InlineData("", "register")]
    [InlineData("   ", "register")]
    [InlineData("tonyl", null)]
    [InlineData("tonyl", "")]
    public async Task Missing_or_blank_credentials_return_400(string? username, string? password)
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginBody(username, password));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
```

- [ ] **Step 5: Run the tests to verify they fail**

```powershell
dotnet test tests/PatientRegistration.Api.Tests/PatientRegistration.Api.Tests.csproj
```

Expected: compile failure — `LoginRequest`/`AuthController` do not exist, and `Program` is not yet accessible to the test project.

- [ ] **Step 6: Implement the options classes and the token service**

Create `src/PatientRegistration.Api/JwtOptions.cs`:

```csharp
namespace PatientRegistration.Api;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Key { get; set; } = string.Empty;

    public string Issuer { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    public int ExpiryMinutes { get; set; } = 5;
}
```

Create `src/PatientRegistration.Api/AuthCredentialsOptions.cs`:

```csharp
namespace PatientRegistration.Api;

/// <summary>
/// The single hardcoded credential pair, bound from the Auth:* configuration section so
/// the values are never literals in code.
/// </summary>
public sealed class AuthCredentialsOptions
{
    public const string SectionName = "Auth";

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
```

Create `src/PatientRegistration.Api/JwtTokenService.cs`:

```csharp
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace PatientRegistration.Api;

public interface IJwtTokenService
{
    string CreateToken(string username);
}

public sealed class JwtTokenService(IOptions<JwtOptions> options) : IJwtTokenService
{
    public string CreateToken(string username)
    {
        var settings = options.Value;
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Key));
        var now = DateTime.UtcNow;

        var token = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: settings.Audience,
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, username),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            ],
            notBefore: now,
            expires: now.AddMinutes(settings.ExpiryMinutes),
            signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
```

- [ ] **Step 7: Implement the login DTOs and controller**

Create `src/PatientRegistration.Api/LoginRequest.cs`:

```csharp
using System.ComponentModel.DataAnnotations;

namespace PatientRegistration.Api;

public sealed record LoginRequest
{
    /// <remarks>
    /// [Required] rejects null, empty, and whitespace-only strings, so blank credentials
    /// are turned into a 400 ValidationProblemDetails by [ApiController] before the action
    /// body runs — they never reach the credential comparison.
    /// </remarks>
    [Required]
    public string Username { get; init; } = string.Empty;

    [Required]
    public string Password { get; init; } = string.Empty;
}
```

Create `src/PatientRegistration.Api/LoginResponse.cs`:

```csharp
namespace PatientRegistration.Api;

public sealed record LoginResponse(string Token);
```

Create `src/PatientRegistration.Api/Controllers/AuthController.cs`:

```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace PatientRegistration.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    IOptions<AuthCredentialsOptions> credentials,
    IJwtTokenService tokenService) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<LoginResponse> Login(LoginRequest request)
    {
        var expected = credentials.Value;

        var usernameMatches = string.Equals(request.Username, expected.Username, StringComparison.Ordinal);
        var passwordMatches = string.Equals(request.Password, expected.Password, StringComparison.Ordinal);

        if (!usernameMatches || !passwordMatches)
        {
            // Deliberately generic and identical for both failure modes: the response must
            // not reveal which field was wrong.
            return Problem(
                detail: "Invalid username or password",
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Unauthorized");
        }

        return Ok(new LoginResponse(tokenService.CreateToken(request.Username)));
    }
}
```

- [ ] **Step 8: Write `Program.cs` with the full DI and middleware wiring**

Replace `src/PatientRegistration.Api/Program.cs` with:

```csharp
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using PatientRegistration.Api;
using PatientRegistration.Application;
using PatientRegistration.Domain;
using PatientRegistration.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

const string CorsPolicyName = "FrontendDevServer";

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.Configure<AuthCredentialsOptions>(
    builder.Configuration.GetSection(AuthCredentialsOptions.SectionName));

// Persistence
builder.Services.AddDbContext<PatientDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("PatientDatabase")));
builder.Services.AddScoped<IPatientRepository, PatientRepository>();

// Application use cases
builder.Services.AddScoped<RegisterPatientHandler>();
builder.Services.AddScoped<GetPatientHandler>();
builder.Services.AddScoped<ListPatientsHandler>();

// Auth
builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? throw new InvalidOperationException(
        "Missing Jwt configuration section. Copy appsettings.Development.json.example to "
        + "appsettings.Development.json and set Jwt:Key.");

if (string.IsNullOrWhiteSpace(jwtOptions.Key))
{
    throw new InvalidOperationException(
        "Jwt:Key is not configured. Copy appsettings.Development.json.example to "
        + "appsettings.Development.json and generate a key of at least 32 characters.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
            ValidateLifetime = true,
            // The default is a 5-minute grace period, which would keep a 5-minute token
            // valid for ~10 minutes and make every expiry test meaningless.
            ClockSkew = TimeSpan.Zero,
        };
    });
builder.Services.AddAuthorization();

// CORS for the Vite dev server
var allowedOrigin = builder.Configuration["Cors:AllowedOrigin"] ?? "http://localhost:5173";
builder.Services.AddCors(options =>
    options.AddPolicy(CorsPolicyName, policy => policy
        .WithOrigins(allowedOrigin)
        .AllowAnyHeader()
        .AllowAnyMethod()));

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Patient Registration API", Version = "v1" });

    // Adds the Authorize button to Swagger UI so protected endpoints can be exercised by
    // hand after calling /api/auth/login.
    options.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste only the token returned by /api/auth/login.",
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme
        {
            Reference = new OpenApiReference
            {
                Type = ReferenceType.SecurityScheme,
                Id = JwtBearerDefaults.AuthenticationScheme,
            },
        }] = Array.Empty<string>(),
    });
});

var app = builder.Build();

// Tests boot the app with an in-memory SQLite database they create themselves, so the
// startup migration is skipped under the Testing environment.
if (!app.Environment.IsEnvironment("Testing"))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<PatientDbContext>().Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors(CorsPolicyName);
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Exposed so WebApplicationFactory<Program> in PatientRegistration.Api.Tests can boot
// this app in-process.
public partial class Program;
```

- [ ] **Step 9: Pin the Api's dev URLs**

Replace the `profiles` section of `src/PatientRegistration.Api/Properties/launchSettings.json` so the ports are fixed — the frontend and the Playwright config both hardcode `https://localhost:7080`:

```json
{
  "$schema": "https://json.schemastore.org/launchsettings.json",
  "profiles": {
    "https": {
      "commandName": "Project",
      "dotnetRunMessages": true,
      "launchBrowser": false,
      "applicationUrl": "https://localhost:7080;http://localhost:5080",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    }
  }
}
```

- [ ] **Step 10: Run the auth tests to verify they pass**

```powershell
dotnet test tests/PatientRegistration.Api.Tests/PatientRegistration.Api.Tests.csproj
```

Expected: PASS — all `AuthControllerTests` green.

- [ ] **Step 11: Trust the local HTTPS development certificate**

```powershell
dotnet dev-certs https --trust
```

Accept the Windows prompt if one appears. Without this the browser refuses the Api's HTTPS endpoint and every frontend request fails for reasons that look nothing like a certificate problem.

- [ ] **Step 12: Manually verify login end to end**

```powershell
dotnet run --project src/PatientRegistration.Api
```

In a second terminal:

```powershell
curl.exe -k -X POST https://localhost:7080/api/auth/login -H "Content-Type: application/json" -d '{"username":"tonyl","password":"register"}'
curl.exe -k -X POST https://localhost:7080/api/auth/login -H "Content-Type: application/json" -d '{"username":"tonyl","password":"nope"}'
```

Expected: the first returns `{"token":"eyJ..."}`; the second returns a 401 `ProblemDetails` containing `Invalid username or password`. Stop the server with Ctrl+C.

- [ ] **Step 13: Commit**

```powershell
git add .
git commit -m "feat: add JWT auth and hardcoded-credential login endpoint"
```

Then confirm the secret file was not included:

```powershell
git show --stat --name-only HEAD
```

Expected: `appsettings.Development.json.example` is listed; `appsettings.Development.json` is **not**.

---

### Task 6: Patients endpoints behind `[Authorize]` + domain error mapping

**Files:**
- Create: `src/PatientRegistration.Api/Controllers/PatientsController.cs`, `src/PatientRegistration.Api/DomainExceptionHandler.cs`
- Modify: `src/PatientRegistration.Api/Program.cs` (two added lines)
- Test: `tests/PatientRegistration.Api.Tests/PatientsControllerTests.cs`

**Interfaces:**
- Consumes: `RegisterPatientHandler`, `GetPatientHandler`, `ListPatientsHandler`, `RegisterPatientRequest`, `PatientResponse` (Task 3); `DomainValidationException` (Task 1); `PatientRegistrationApiFactory` and its credential/JWT constants (Task 5)
- Produces: `POST /api/patients`, `GET /api/patients`, `GET /api/patients/{id:guid}`, all requiring a bearer token; `sealed class DomainExceptionHandler : IExceptionHandler`

- [ ] **Step 1: Write the failing patients-endpoint tests**

Create `tests/PatientRegistration.Api.Tests/PatientsControllerTests.cs`:

```csharp
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace PatientRegistration.Api.Tests;

public sealed class PatientsControllerTests : IClassFixture<PatientRegistrationApiFactory>
{
    private readonly PatientRegistrationApiFactory _factory;

    public PatientsControllerTests(PatientRegistrationApiFactory factory) => _factory = factory;

    private sealed record LoginBody(string username, string password);

    private sealed record TokenBody(string Token);

    private sealed record NewPatient(
        string firstName,
        string lastName,
        string dateOfBirth,
        string sex,
        string? phoneNumber,
        string? email,
        string street,
        string city,
        string state,
        string postalCode);

    private sealed record PatientBody(
        Guid Id,
        string FirstName,
        string LastName,
        string DateOfBirth,
        string Sex,
        string? PhoneNumber,
        string? Email,
        string Street,
        string City,
        string State,
        string PostalCode);

    private static NewPatient ValidPatient(string lastName = "Lovelace") => new(
        firstName: "Ada",
        lastName: lastName,
        dateOfBirth: "1815-12-10",
        sex: "Female",
        phoneNumber: "555-0100",
        email: "ada@example.com",
        street: "1 Main St",
        city: "Springfield",
        state: "IL",
        postalCode: "62701");

    private async Task<HttpClient> CreateAuthenticatedClientAsync()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginBody(PatientRegistrationApiFactory.ValidUsername, PatientRegistrationApiFactory.ValidPassword));
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<TokenBody>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.Token);
        return client;
    }

    /// <summary>
    /// Builds a correctly signed token that expired ten minutes ago, to prove lifetime
    /// validation is actually on (and that ClockSkew is zero).
    /// </summary>
    private static string CreateExpiredToken()
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(PatientRegistrationApiFactory.JwtKey));
        var token = new JwtSecurityToken(
            issuer: PatientRegistrationApiFactory.JwtIssuer,
            audience: PatientRegistrationApiFactory.JwtAudience,
            claims: [new Claim(JwtRegisteredClaimNames.Sub, PatientRegistrationApiFactory.ValidUsername)],
            notBefore: DateTime.UtcNow.AddMinutes(-20),
            expires: DateTime.UtcNow.AddMinutes(-10),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    [Fact]
    public async Task List_without_a_token_returns_401()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/patients");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Register_without_a_token_returns_401()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/patients", ValidPatient());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Get_by_id_without_a_token_returns_401()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/patients/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task An_expired_token_returns_401()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", CreateExpiredToken());

        var response = await client.GetAsync("/api/patients");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_malformed_token_returns_401()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", "not-a-real-jwt");

        var response = await client.GetAsync("/api/patients");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Register_with_a_token_returns_201_with_a_location_header()
    {
        var client = await CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync("/api/patients", ValidPatient("Created"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        var body = await response.Content.ReadFromJsonAsync<PatientBody>();
        Assert.NotNull(body);
        Assert.NotEqual(Guid.Empty, body.Id);
        Assert.Equal("Ada", body.FirstName);
        Assert.Equal("Created", body.LastName);
        Assert.Equal("1815-12-10", body.DateOfBirth);
        Assert.Equal("Female", body.Sex);
    }

    [Fact]
    public async Task A_registered_patient_can_be_fetched_by_id()
    {
        var client = await CreateAuthenticatedClientAsync();
        var created = await client.PostAsJsonAsync("/api/patients", ValidPatient("Fetchable"));
        var createdBody = await created.Content.ReadFromJsonAsync<PatientBody>();

        var response = await client.GetAsync($"/api/patients/{createdBody!.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var fetched = await response.Content.ReadFromJsonAsync<PatientBody>();
        Assert.Equal(createdBody.Id, fetched!.Id);
        Assert.Equal("Fetchable", fetched.LastName);
    }

    [Fact]
    public async Task A_registered_patient_appears_in_the_list()
    {
        var client = await CreateAuthenticatedClientAsync();
        await client.PostAsJsonAsync("/api/patients", ValidPatient("Listed"));

        var response = await client.GetAsync("/api/patients");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var patients = await response.Content.ReadFromJsonAsync<List<PatientBody>>();
        Assert.NotNull(patients);
        Assert.Contains(patients, p => p.LastName == "Listed");
    }

    [Fact]
    public async Task Get_by_an_unknown_id_returns_404()
    {
        var client = await CreateAuthenticatedClientAsync();

        var response = await client.GetAsync($"/api/patients/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Register_with_a_future_date_of_birth_returns_400_problem_details()
    {
        var client = await CreateAuthenticatedClientAsync();
        var tomorrow = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1).ToString("yyyy-MM-dd");

        var response = await client.PostAsJsonAsync(
            "/api/patients",
            ValidPatient() with { dateOfBirth = tomorrow });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadAsStringAsync();
        Assert.Contains("Date of birth cannot be in the future.", problem);
    }

    [Fact]
    public async Task Register_with_no_contact_method_returns_400_problem_details()
    {
        var client = await CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync(
            "/api/patients",
            ValidPatient() with { phoneNumber = null, email = null });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadAsStringAsync();
        Assert.Contains("At least one contact method", problem);
    }

    [Fact]
    public async Task Register_with_a_malformed_email_returns_400_problem_details()
    {
        var client = await CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync(
            "/api/patients",
            ValidPatient() with { email = "not-an-email" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadAsStringAsync();
        Assert.Contains("Email is not a valid email address.", problem);
    }
}
```

- [ ] **Step 2: Run the tests to verify they fail**

```powershell
dotnet test tests/PatientRegistration.Api.Tests/PatientRegistration.Api.Tests.csproj --filter "FullyQualifiedName~PatientsControllerTests"
```

Expected: the 401 tests may already pass (no route exists → 404, so they will actually FAIL), and every other test fails — there is no `/api/patients` route yet. Confirm you see failures, not errors about missing types.

- [ ] **Step 3: Implement the domain exception handler**

Create `src/PatientRegistration.Api/DomainExceptionHandler.cs`:

```csharp
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PatientRegistration.Domain;

namespace PatientRegistration.Api;

/// <summary>
/// Translates a domain invariant violation into a 400 ProblemDetails. Any other exception
/// is left unhandled (returns false) so it falls through to the framework's default 500
/// ProblemDetails, which never leaks a stack trace.
/// </summary>
public sealed class DomainExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not DomainValidationException)
        {
            return false;
        }

        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed",
                Detail = exception.Message,
            },
        });
    }
}
```

- [ ] **Step 4: Implement the patients controller**

Create `src/PatientRegistration.Api/Controllers/PatientsController.cs`:

```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PatientRegistration.Application;

namespace PatientRegistration.Api.Controllers;

/// <summary>
/// [Authorize] is applied at the class level, which covers all three actions — a request
/// without a valid bearer token is rejected with 401 by the JWT middleware before any
/// action body runs.
/// </summary>
[ApiController]
[Route("api/patients")]
[Authorize]
public sealed class PatientsController(
    RegisterPatientHandler registerHandler,
    GetPatientHandler getHandler,
    ListPatientsHandler listHandler) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(PatientResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PatientResponse>> Register(
        RegisterPatientRequest request,
        CancellationToken ct)
    {
        var response = await registerHandler.HandleAsync(request, ct);

        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<PatientResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<PatientResponse>>> List(CancellationToken ct) =>
        Ok(await listHandler.HandleAsync(ct));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(PatientResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PatientResponse>> GetById(Guid id, CancellationToken ct)
    {
        var response = await getHandler.HandleAsync(id, ct);

        return response is null ? NotFound() : Ok(response);
    }
}
```

- [ ] **Step 5: Register the exception handler in `Program.cs`**

In `src/PatientRegistration.Api/Program.cs`, add the handler registration immediately after the existing `builder.Services.AddProblemDetails();` line:

```csharp
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
```

And add the middleware as the first line after `var app = builder.Build();` — before the migration block, so it wraps everything downstream:

```csharp
var app = builder.Build();

app.UseExceptionHandler();
```

- [ ] **Step 6: Run the full backend test suite to verify it passes**

```powershell
dotnet test
```

Expected: PASS — every project's tests green (Domain, Application incl. SQLite round-trip, Api incl. auth and patients).

- [ ] **Step 7: Commit**

```powershell
git add .
git commit -m "feat: add authorized patient endpoints and domain error mapping"
```

---

### Task 7: Frontend scaffold, API client, auth context, and login page

**Files:**
- Create: `frontend/` Vite project (`package.json`, `vite.config.ts`, `tsconfig*.json`, `index.html`, `src/main.tsx`)
- Create: `frontend/.env.development`, `frontend/src/test/setup.ts`
- Create: `frontend/src/api/client.ts`, `frontend/src/api/auth.ts`, `frontend/src/api/patients.ts`
- Create: `frontend/src/context/AuthContext.tsx`, `frontend/src/pages/LoginPage.tsx`, `frontend/src/App.tsx`
- Test: `frontend/src/pages/LoginPage.test.tsx`

**Interfaces:**
- Consumes: `POST /api/auth/login` returning `{ token }` or a 401 `ProblemDetails` (Task 5)
- Produces:
  - `client.ts`: `apiRequest<T>(path: string, options?: { method?: string; body?: unknown; authenticated?: boolean }): Promise<T>`, `ApiError` (with `status: number`), `readStoredToken(): string | null`, `writeStoredToken(token: string): void`, `clearStoredToken(): void`, `setUnauthorizedHandler(handler: (() => void) | null): void`, `TOKEN_STORAGE_KEY`
  - `auth.ts`: `requestToken(username: string, password: string): Promise<string>`
  - `patients.ts`: `interface Patient`, `interface NewPatient`, `listPatients()`, `getPatient(id: string)`, `registerPatient(patient: NewPatient)`
  - `AuthContext.tsx`: `AuthContext` (exported for tests), `AuthProvider`, `useAuth(): { token, isAuthenticated, login, logout }`
  - Routes `/login` and `/` (redirect to `/patients`)

- [ ] **Step 1: Scaffold the Vite project and install dependencies**

```powershell
cd C:\Users\tonyy\OneDrive\Documents\GitHub\PatientRegistration
npm create vite@latest frontend -- --template react-ts
cd frontend
npm install
npm install react-router-dom@6
npm install -D vitest @testing-library/react @testing-library/user-event @testing-library/jest-dom jsdom @playwright/test
npx playwright install chromium
```

- [ ] **Step 2: Configure Vite, Vitest, and the API base URL**

Replace `frontend/vite.config.ts`:

```ts
/// <reference types="vitest" />
import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    strictPort: true,
  },
  test: {
    environment: 'jsdom',
    globals: true,
    setupFiles: ['./src/test/setup.ts'],
    include: ['src/**/*.test.{ts,tsx}'],
  },
});
```

Create `frontend/src/test/setup.ts`:

```ts
import '@testing-library/jest-dom/vitest';
```

Create `frontend/.env.development`:

```
VITE_API_BASE_URL=https://localhost:7080
```

Replace the `scripts` block in `frontend/package.json` with:

```json
"scripts": {
  "dev": "vite",
  "build": "tsc -b && vite build",
  "preview": "vite preview",
  "test": "vitest run",
  "test:watch": "vitest",
  "test:e2e": "playwright test"
}
```

- [ ] **Step 3: Write the failing login-page tests**

Create `frontend/src/pages/LoginPage.test.tsx`:

```tsx
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { describe, expect, it, vi } from 'vitest';
import { ApiError } from '../api/client';
import { AuthContext, type AuthContextValue } from '../context/AuthContext';
import { LoginPage } from './LoginPage';

function renderLoginPage(overrides: Partial<AuthContextValue> = {}) {
  const login = overrides.login ?? vi.fn().mockResolvedValue(undefined);
  const value: AuthContextValue = {
    token: null,
    isAuthenticated: false,
    login,
    logout: vi.fn(),
    ...overrides,
  };

  render(
    <MemoryRouter>
      <AuthContext.Provider value={value}>
        <LoginPage />
      </AuthContext.Provider>
    </MemoryRouter>,
  );

  return { login };
}

describe('LoginPage', () => {
  it('shows required-field errors and makes no login call when submitted empty', async () => {
    const { login } = renderLoginPage();

    await userEvent.click(screen.getByRole('button', { name: /sign in/i }));

    expect(screen.getByText('Username is required')).toBeInTheDocument();
    expect(screen.getByText('Password is required')).toBeInTheDocument();
    expect(login).not.toHaveBeenCalled();
  });

  it('shows only the password error when just the password is missing', async () => {
    const { login } = renderLoginPage();

    await userEvent.type(screen.getByLabelText(/username/i), 'tonyl');
    await userEvent.click(screen.getByRole('button', { name: /sign in/i }));

    expect(screen.queryByText('Username is required')).not.toBeInTheDocument();
    expect(screen.getByText('Password is required')).toBeInTheDocument();
    expect(login).not.toHaveBeenCalled();
  });

  it('calls login with the entered credentials', async () => {
    const { login } = renderLoginPage();

    await userEvent.type(screen.getByLabelText(/username/i), 'tonyl');
    await userEvent.type(screen.getByLabelText(/password/i), 'register');
    await userEvent.click(screen.getByRole('button', { name: /sign in/i }));

    expect(login).toHaveBeenCalledWith('tonyl', 'register');
  });

  it('renders the login-error element when the API rejects the credentials', async () => {
    const login = vi.fn().mockRejectedValue(new ApiError(401, 'Invalid username or password'));
    renderLoginPage({ login });

    await userEvent.type(screen.getByLabelText(/username/i), 'tonyl');
    await userEvent.type(screen.getByLabelText(/password/i), 'wrong');
    await userEvent.click(screen.getByRole('button', { name: /sign in/i }));

    expect(await screen.findByTestId('login-error')).toHaveTextContent(
      'Invalid username or password',
    );
  });

  it('clears a previous error when the form is resubmitted', async () => {
    const login = vi
      .fn()
      .mockRejectedValueOnce(new ApiError(401, 'Invalid username or password'))
      .mockResolvedValueOnce(undefined);
    renderLoginPage({ login });

    await userEvent.type(screen.getByLabelText(/username/i), 'tonyl');
    await userEvent.type(screen.getByLabelText(/password/i), 'wrong');
    await userEvent.click(screen.getByRole('button', { name: /sign in/i }));
    expect(await screen.findByTestId('login-error')).toBeInTheDocument();

    await userEvent.clear(screen.getByLabelText(/password/i));
    await userEvent.type(screen.getByLabelText(/password/i), 'register');
    await userEvent.click(screen.getByRole('button', { name: /sign in/i }));

    expect(screen.queryByTestId('login-error')).not.toBeInTheDocument();
  });
});
```

- [ ] **Step 4: Run the tests to verify they fail**

```powershell
cd C:\Users\tonyy\OneDrive\Documents\GitHub\PatientRegistration\frontend
npm test
```

Expected: FAIL — cannot resolve `../api/client`, `../context/AuthContext`, or `./LoginPage`.

- [ ] **Step 5: Implement the API client**

Create `frontend/src/api/client.ts`:

```ts
const BASE_URL = (import.meta.env.VITE_API_BASE_URL as string | undefined) ?? 'https://localhost:7080';

export const TOKEN_STORAGE_KEY = 'patientRegistration.token';

export class ApiError extends Error {
  constructor(
    readonly status: number,
    message: string,
  ) {
    super(message);
    this.name = 'ApiError';
  }
}

let unauthorizedHandler: (() => void) | null = null;

/**
 * Registered by AuthProvider so a 401 on any authenticated request can clear the session
 * and route back to /login from one place.
 */
export function setUnauthorizedHandler(handler: (() => void) | null): void {
  unauthorizedHandler = handler;
}

export function readStoredToken(): string | null {
  return localStorage.getItem(TOKEN_STORAGE_KEY);
}

export function writeStoredToken(token: string): void {
  localStorage.setItem(TOKEN_STORAGE_KEY, token);
}

export function clearStoredToken(): void {
  localStorage.removeItem(TOKEN_STORAGE_KEY);
}

interface RequestOptions {
  method?: string;
  body?: unknown;
  /**
   * Whether this request carries the session token. Set to false for the login call:
   * a 401 there means "wrong credentials", not "session expired", and must NOT trigger
   * the global redirect — the login page needs to render the error itself.
   */
  authenticated?: boolean;
}

export async function apiRequest<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const { method = 'GET', body, authenticated = true } = options;

  const headers: Record<string, string> = { 'Content-Type': 'application/json' };
  if (authenticated) {
    const token = readStoredToken();
    if (token) {
      headers.Authorization = `Bearer ${token}`;
    }
  }

  const response = await fetch(`${BASE_URL}${path}`, {
    method,
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
  });

  if (response.status === 401 && authenticated) {
    clearStoredToken();
    unauthorizedHandler?.();
    throw new ApiError(401, 'Your session has expired. Please sign in again.');
  }

  if (!response.ok) {
    throw new ApiError(response.status, await readProblemDetail(response));
  }

  if (response.status === 204) {
    return undefined as T;
  }

  return (await response.json()) as T;
}

async function readProblemDetail(response: Response): Promise<string> {
  try {
    const problem = (await response.json()) as { detail?: string; title?: string };
    return problem.detail ?? problem.title ?? `Request failed with status ${response.status}`;
  } catch {
    return `Request failed with status ${response.status}`;
  }
}
```

Create `frontend/src/api/auth.ts`:

```ts
import { apiRequest } from './client';

export async function requestToken(username: string, password: string): Promise<string> {
  const response = await apiRequest<{ token: string }>('/api/auth/login', {
    method: 'POST',
    body: { username, password },
    // Opt out of the global 401 interceptor — see RequestOptions.authenticated.
    authenticated: false,
  });

  return response.token;
}
```

Create `frontend/src/api/patients.ts`:

```ts
import { apiRequest } from './client';

export interface Patient {
  id: string;
  firstName: string;
  lastName: string;
  dateOfBirth: string;
  sex: string;
  phoneNumber: string | null;
  email: string | null;
  street: string;
  city: string;
  state: string;
  postalCode: string;
}

export interface NewPatient {
  firstName: string;
  lastName: string;
  dateOfBirth: string;
  sex: string;
  phoneNumber: string | null;
  email: string | null;
  street: string;
  city: string;
  state: string;
  postalCode: string;
}

export function listPatients(): Promise<Patient[]> {
  return apiRequest<Patient[]>('/api/patients');
}

export function getPatient(id: string): Promise<Patient> {
  return apiRequest<Patient>(`/api/patients/${id}`);
}

export function registerPatient(patient: NewPatient): Promise<Patient> {
  return apiRequest<Patient>('/api/patients', { method: 'POST', body: patient });
}
```

- [ ] **Step 6: Implement the auth context**

Create `frontend/src/context/AuthContext.tsx`:

```tsx
import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import type { ReactNode } from 'react';
import { useNavigate } from 'react-router-dom';
import { requestToken } from '../api/auth';
import {
  clearStoredToken,
  readStoredToken,
  setUnauthorizedHandler,
  writeStoredToken,
} from '../api/client';

export interface AuthContextValue {
  token: string | null;
  isAuthenticated: boolean;
  login: (username: string, password: string) => Promise<void>;
  logout: () => void;
}

export const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  // Seeded from localStorage so a page refresh does not log the user out.
  const [token, setToken] = useState<string | null>(() => readStoredToken());
  const navigate = useNavigate();

  const logout = useCallback(() => {
    clearStoredToken();
    setToken(null);
    navigate('/login', { replace: true });
  }, [navigate]);

  // One place handles an expired or invalid token on any authenticated request.
  useEffect(() => {
    setUnauthorizedHandler(() => {
      setToken(null);
      navigate('/login', { replace: true });
    });

    return () => setUnauthorizedHandler(null);
  }, [navigate]);

  const login = useCallback(async (username: string, password: string) => {
    const issuedToken = await requestToken(username, password);
    writeStoredToken(issuedToken);
    setToken(issuedToken);
  }, []);

  const value = useMemo<AuthContextValue>(
    () => ({ token, isAuthenticated: token !== null, login, logout }),
    [token, login, logout],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext);

  if (context === null) {
    throw new Error('useAuth must be used inside an AuthProvider');
  }

  return context;
}
```

- [ ] **Step 7: Implement the login page**

Create `frontend/src/pages/LoginPage.tsx`:

```tsx
import { useState } from 'react';
import type { FormEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';

export function LoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate();

  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [usernameError, setUsernameError] = useState<string | null>(null);
  const [passwordError, setPasswordError] = useState<string | null>(null);
  const [submitError, setSubmitError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    // Clear previous results first so a resubmit never shows a stale error.
    setSubmitError(null);
    const missingUsername = username.trim().length === 0;
    const missingPassword = password.trim().length === 0;
    setUsernameError(missingUsername ? 'Username is required' : null);
    setPasswordError(missingPassword ? 'Password is required' : null);

    // Required-field validation blocks the request entirely — no network call is made.
    if (missingUsername || missingPassword) {
      return;
    }

    setIsSubmitting(true);
    try {
      await login(username, password);
      navigate('/patients', { replace: true });
    } catch {
      // Always the generic message, whichever field was actually wrong.
      setSubmitError('Invalid username or password');
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <main style={{ maxWidth: '20rem', margin: '4rem auto', fontFamily: 'system-ui' }}>
      <h1>Patient Registration</h1>

      <form onSubmit={handleSubmit} noValidate>
        <div>
          <label htmlFor="username">Username</label>
          <input
            id="username"
            name="username"
            value={username}
            onChange={(event) => setUsername(event.target.value)}
            autoComplete="username"
          />
          {usernameError !== null && (
            <p data-testid="username-error" role="alert">
              {usernameError}
            </p>
          )}
        </div>

        <div>
          <label htmlFor="password">Password</label>
          <input
            id="password"
            name="password"
            type="password"
            value={password}
            onChange={(event) => setPassword(event.target.value)}
            autoComplete="current-password"
          />
          {passwordError !== null && (
            <p data-testid="password-error" role="alert">
              {passwordError}
            </p>
          )}
        </div>

        <button type="submit" disabled={isSubmitting}>
          {isSubmitting ? 'Signing in…' : 'Sign in'}
        </button>

        {submitError !== null && (
          <p data-testid="login-error" role="alert">
            {submitError}
          </p>
        )}
      </form>
    </main>
  );
}
```

- [ ] **Step 8: Wire up the app shell and routes**

Replace `frontend/src/App.tsx`:

```tsx
import { Navigate, Route, Routes } from 'react-router-dom';
import { AuthProvider } from './context/AuthContext';
import { LoginPage } from './pages/LoginPage';

export default function App() {
  return (
    <AuthProvider>
      <Routes>
        <Route path="/login" element={<LoginPage />} />
        <Route path="/" element={<Navigate to="/patients" replace />} />
      </Routes>
    </AuthProvider>
  );
}
```

Replace `frontend/src/main.tsx`:

```tsx
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { BrowserRouter } from 'react-router-dom';
import App from './App';

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <BrowserRouter>
      <App />
    </BrowserRouter>
  </StrictMode>,
);
```

`AuthProvider` must sit inside `BrowserRouter` because it calls `useNavigate`.

Delete the template leftovers:

```powershell
Remove-Item frontend/src/App.css -ErrorAction SilentlyContinue
Remove-Item frontend/src/index.css -ErrorAction SilentlyContinue
Remove-Item frontend/src/assets/react.svg -ErrorAction SilentlyContinue
```

If `main.tsx` still imports `./index.css`, remove that import line.

- [ ] **Step 9: Run the tests to verify they pass**

```powershell
cd C:\Users\tonyy\OneDrive\Documents\GitHub\PatientRegistration\frontend
npm test
```

Expected: PASS — all five `LoginPage` tests green.

- [ ] **Step 10: Verify the build typechecks**

```powershell
npm run build
```

Expected: no TypeScript errors.

- [ ] **Step 11: Commit**

```powershell
cd C:\Users\tonyy\OneDrive\Documents\GitHub\PatientRegistration
git add .
git commit -m "feat: add React frontend with api client, auth context, and login page"
```

---

### Task 8: Route guard and the three patient pages

**Files:**
- Create: `frontend/src/components/RequireAuth.tsx`, `frontend/src/pages/PatientListPage.tsx`, `frontend/src/pages/RegisterPatientPage.tsx`, `frontend/src/pages/PatientDetailPage.tsx`
- Modify: `frontend/src/App.tsx`
- Test: `frontend/src/components/RequireAuth.test.tsx`

**Interfaces:**
- Consumes: `useAuth` (Task 7); `listPatients`, `getPatient`, `registerPatient`, `Patient`, `NewPatient`, `ApiError` (Task 7)
- Produces: `RequireAuth` wrapper component; routes `/patients`, `/patients/new`, `/patients/:id`. Test hooks used later by Playwright: `data-testid="patient-list"`, `data-testid="patient-row"`, `data-testid="empty-patient-list"`, `data-testid="register-error"`, `data-testid="patient-detail"`, `data-testid="logout-button"`.

- [ ] **Step 1: Write the failing route-guard test**

Create `frontend/src/components/RequireAuth.test.tsx`:

```tsx
import { render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { describe, expect, it, vi } from 'vitest';
import { AuthContext, type AuthContextValue } from '../context/AuthContext';
import { RequireAuth } from './RequireAuth';

function renderGuard(token: string | null) {
  const value: AuthContextValue = {
    token,
    isAuthenticated: token !== null,
    login: vi.fn(),
    logout: vi.fn(),
  };

  render(
    <MemoryRouter initialEntries={['/patients']}>
      <AuthContext.Provider value={value}>
        <Routes>
          <Route path="/login" element={<p>login page</p>} />
          <Route
            path="/patients"
            element={
              <RequireAuth>
                <p>protected content</p>
              </RequireAuth>
            }
          />
        </Routes>
      </AuthContext.Provider>
    </MemoryRouter>,
  );
}

describe('RequireAuth', () => {
  it('renders the protected content when a token is present', () => {
    renderGuard('a-token');

    expect(screen.getByText('protected content')).toBeInTheDocument();
  });

  it('redirects to the login page when no token is present', () => {
    renderGuard(null);

    expect(screen.getByText('login page')).toBeInTheDocument();
    expect(screen.queryByText('protected content')).not.toBeInTheDocument();
  });
});
```

- [ ] **Step 2: Run the test to verify it fails**

```powershell
cd C:\Users\tonyy\OneDrive\Documents\GitHub\PatientRegistration\frontend
npm test
```

Expected: FAIL — cannot resolve `./RequireAuth`.

- [ ] **Step 3: Implement the route guard**

Create `frontend/src/components/RequireAuth.tsx`:

```tsx
import type { ReactNode } from 'react';
import { Navigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';

export function RequireAuth({ children }: { children: ReactNode }) {
  const { isAuthenticated } = useAuth();

  if (!isAuthenticated) {
    return <Navigate to="/login" replace />;
  }

  return <>{children}</>;
}
```

- [ ] **Step 4: Run the test to verify it passes**

```powershell
npm test
```

Expected: PASS — both `RequireAuth` tests plus the five `LoginPage` tests.

- [ ] **Step 5: Implement the patient list page**

Create `frontend/src/pages/PatientListPage.tsx`:

```tsx
import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { listPatients, type Patient } from '../api/patients';
import { useAuth } from '../context/AuthContext';

export function PatientListPage() {
  const { logout } = useAuth();
  const [patients, setPatients] = useState<Patient[] | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;

    listPatients()
      .then((result) => {
        if (!cancelled) {
          setPatients(result);
        }
      })
      .catch((caught: unknown) => {
        // A 401 has already been handled globally by the api client (session cleared and
        // redirected), so anything landing here is a different failure worth showing.
        if (!cancelled) {
          setError(caught instanceof Error ? caught.message : 'Could not load patients.');
        }
      });

    return () => {
      cancelled = true;
    };
  }, []);

  return (
    <main style={{ maxWidth: '50rem', margin: '2rem auto', fontFamily: 'system-ui' }}>
      <header style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
        <h1>Patients</h1>
        <button type="button" data-testid="logout-button" onClick={logout}>
          Sign out
        </button>
      </header>

      <p>
        <Link to="/patients/new" data-testid="register-patient-link">
          Register a new patient
        </Link>
      </p>

      {error !== null && (
        <p data-testid="patient-list-error" role="alert">
          {error}
        </p>
      )}

      {patients === null && error === null && <p>Loading…</p>}

      {patients !== null && patients.length === 0 && (
        <p data-testid="empty-patient-list">No patients registered yet.</p>
      )}

      {patients !== null && patients.length > 0 && (
        <table data-testid="patient-list">
          <thead>
            <tr>
              <th>Name</th>
              <th>Date of birth</th>
              <th>Sex</th>
              <th>Contact</th>
            </tr>
          </thead>
          <tbody>
            {patients.map((patient) => (
              <tr key={patient.id} data-testid="patient-row">
                <td>
                  <Link to={`/patients/${patient.id}`}>
                    {patient.lastName}, {patient.firstName}
                  </Link>
                </td>
                <td>{patient.dateOfBirth}</td>
                <td>{patient.sex}</td>
                <td>{patient.phoneNumber ?? patient.email}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </main>
  );
}
```

- [ ] **Step 6: Implement the registration page**

Create `frontend/src/pages/RegisterPatientPage.tsx`:

```tsx
import { useState } from 'react';
import type { FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { registerPatient, type NewPatient } from '../api/patients';

const emptyForm: NewPatient = {
  firstName: '',
  lastName: '',
  dateOfBirth: '',
  sex: 'Unspecified',
  phoneNumber: '',
  email: '',
  street: '',
  city: '',
  state: '',
  postalCode: '',
};

export function RegisterPatientPage() {
  const navigate = useNavigate();
  const [form, setForm] = useState<NewPatient>(emptyForm);
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  function update<K extends keyof NewPatient>(field: K, value: NewPatient[K]) {
    setForm((current) => ({ ...current, [field]: value }));
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError(null);
    setIsSubmitting(true);

    try {
      // Send blank optional fields as null so ContactInfo sees "absent", not "empty".
      const created = await registerPatient({
        ...form,
        phoneNumber: form.phoneNumber?.trim() ? form.phoneNumber : null,
        email: form.email?.trim() ? form.email : null,
      });
      navigate(`/patients/${created.id}`, { replace: true });
    } catch (caught: unknown) {
      // The API returns the domain's own message in ProblemDetails.detail, which the api
      // client has already unwrapped into the Error message.
      setError(caught instanceof Error ? caught.message : 'Could not register the patient.');
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <main style={{ maxWidth: '30rem', margin: '2rem auto', fontFamily: 'system-ui' }}>
      <h1>Register a patient</h1>

      <form onSubmit={handleSubmit} noValidate>
        <label htmlFor="firstName">First name</label>
        <input
          id="firstName"
          value={form.firstName}
          onChange={(event) => update('firstName', event.target.value)}
        />

        <label htmlFor="lastName">Last name</label>
        <input
          id="lastName"
          value={form.lastName}
          onChange={(event) => update('lastName', event.target.value)}
        />

        <label htmlFor="dateOfBirth">Date of birth</label>
        <input
          id="dateOfBirth"
          type="date"
          value={form.dateOfBirth}
          onChange={(event) => update('dateOfBirth', event.target.value)}
        />

        <label htmlFor="sex">Sex</label>
        <select id="sex" value={form.sex} onChange={(event) => update('sex', event.target.value)}>
          <option value="Female">Female</option>
          <option value="Male">Male</option>
          <option value="Other">Other</option>
          <option value="Unspecified">Unspecified</option>
        </select>

        <label htmlFor="phoneNumber">Phone number</label>
        <input
          id="phoneNumber"
          value={form.phoneNumber ?? ''}
          onChange={(event) => update('phoneNumber', event.target.value)}
        />

        <label htmlFor="email">Email</label>
        <input
          id="email"
          value={form.email ?? ''}
          onChange={(event) => update('email', event.target.value)}
        />

        <label htmlFor="street">Street</label>
        <input
          id="street"
          value={form.street}
          onChange={(event) => update('street', event.target.value)}
        />

        <label htmlFor="city">City</label>
        <input id="city" value={form.city} onChange={(event) => update('city', event.target.value)} />

        <label htmlFor="state">State</label>
        <input
          id="state"
          value={form.state}
          onChange={(event) => update('state', event.target.value)}
        />

        <label htmlFor="postalCode">Postal code</label>
        <input
          id="postalCode"
          value={form.postalCode}
          onChange={(event) => update('postalCode', event.target.value)}
        />

        <button type="submit" disabled={isSubmitting}>
          {isSubmitting ? 'Registering…' : 'Register patient'}
        </button>

        {error !== null && (
          <p data-testid="register-error" role="alert">
            {error}
          </p>
        )}
      </form>

      <p>
        <Link to="/patients">Back to patients</Link>
      </p>
    </main>
  );
}
```

- [ ] **Step 7: Implement the detail page**

Create `frontend/src/pages/PatientDetailPage.tsx`:

```tsx
import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { getPatient, type Patient } from '../api/patients';

export function PatientDetailPage() {
  const { id } = useParams<{ id: string }>();
  const [patient, setPatient] = useState<Patient | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (id === undefined) {
      return;
    }

    let cancelled = false;

    getPatient(id)
      .then((result) => {
        if (!cancelled) {
          setPatient(result);
        }
      })
      .catch((caught: unknown) => {
        if (!cancelled) {
          setError(caught instanceof Error ? caught.message : 'Could not load the patient.');
        }
      });

    return () => {
      cancelled = true;
    };
  }, [id]);

  return (
    <main style={{ maxWidth: '30rem', margin: '2rem auto', fontFamily: 'system-ui' }}>
      <h1>Patient details</h1>

      {error !== null && (
        <p data-testid="patient-detail-error" role="alert">
          {error}
        </p>
      )}

      {patient === null && error === null && <p>Loading…</p>}

      {patient !== null && (
        <dl data-testid="patient-detail">
          <dt>Name</dt>
          <dd>
            {patient.firstName} {patient.lastName}
          </dd>
          <dt>Date of birth</dt>
          <dd>{patient.dateOfBirth}</dd>
          <dt>Sex</dt>
          <dd>{patient.sex}</dd>
          <dt>Phone</dt>
          <dd>{patient.phoneNumber ?? '—'}</dd>
          <dt>Email</dt>
          <dd>{patient.email ?? '—'}</dd>
          <dt>Address</dt>
          <dd>
            {patient.street}, {patient.city}, {patient.state} {patient.postalCode}
          </dd>
        </dl>
      )}

      <p>
        <Link to="/patients">Back to patients</Link>
      </p>
    </main>
  );
}
```

- [ ] **Step 8: Add the protected routes**

Replace `frontend/src/App.tsx`:

```tsx
import { Navigate, Route, Routes } from 'react-router-dom';
import { RequireAuth } from './components/RequireAuth';
import { AuthProvider } from './context/AuthContext';
import { LoginPage } from './pages/LoginPage';
import { PatientDetailPage } from './pages/PatientDetailPage';
import { PatientListPage } from './pages/PatientListPage';
import { RegisterPatientPage } from './pages/RegisterPatientPage';

export default function App() {
  return (
    <AuthProvider>
      <Routes>
        <Route path="/login" element={<LoginPage />} />
        <Route
          path="/patients"
          element={
            <RequireAuth>
              <PatientListPage />
            </RequireAuth>
          }
        />
        <Route
          path="/patients/new"
          element={
            <RequireAuth>
              <RegisterPatientPage />
            </RequireAuth>
          }
        />
        <Route
          path="/patients/:id"
          element={
            <RequireAuth>
              <PatientDetailPage />
            </RequireAuth>
          }
        />
        <Route path="/" element={<Navigate to="/patients" replace />} />
        <Route path="*" element={<Navigate to="/patients" replace />} />
      </Routes>
    </AuthProvider>
  );
}
```

- [ ] **Step 9: Run the tests and the build**

```powershell
npm test
npm run build
```

Expected: PASS and no TypeScript errors.

- [ ] **Step 10: Verify the full flow by hand**

In one terminal:

```powershell
cd C:\Users\tonyy\OneDrive\Documents\GitHub\PatientRegistration
dotnet run --project src/PatientRegistration.Api
```

In a second terminal:

```powershell
cd C:\Users\tonyy\OneDrive\Documents\GitHub\PatientRegistration\frontend
npm run dev
```

Open `http://localhost:5173/patients`. Expected: redirected to `/login`; signing in with `tonyl` / `register` lands on the (empty) patient list; registering a patient navigates to its detail page; that patient then appears in the list. Stop both servers.

- [ ] **Step 11: Commit**

```powershell
cd C:\Users\tonyy\OneDrive\Documents\GitHub\PatientRegistration
git add .
git commit -m "feat: add route guard and patient list, register, and detail pages"
```

---

### Task 9: Playwright E2E suite and the README

**Files:**
- Create: `frontend/playwright.config.ts`, `frontend/e2e/login.spec.ts`, `frontend/e2e/session.spec.ts`
- Create: `README.md`

**Interfaces:**
- Consumes: the running Api on `https://localhost:7080` (Task 5), the frontend on `http://localhost:5173`, and the `data-testid` hooks from Tasks 7–8
- Produces: `npm run test:e2e` covering all six spec scenarios

- [ ] **Step 1: Configure Playwright**

Create `frontend/playwright.config.ts`:

```ts
import { defineConfig, devices } from '@playwright/test';

export default defineConfig({
  testDir: './e2e',
  fullyParallel: false,
  forbidOnly: !!process.env.CI,
  retries: 0,
  reporter: 'list',
  use: {
    baseURL: 'http://localhost:5173',
    // The Api uses the local ASP.NET development certificate, which Playwright's bundled
    // browser does not trust even after `dotnet dev-certs https --trust`.
    ignoreHTTPSErrors: true,
    trace: 'retain-on-failure',
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
  webServer: [
    {
      command: 'dotnet run --project ../src/PatientRegistration.Api',
      url: 'https://localhost:7080/swagger/index.html',
      env: { ASPNETCORE_ENVIRONMENT: 'Development' },
      ignoreHTTPSErrors: true,
      reuseExistingServer: !process.env.CI,
      timeout: 180_000,
    },
    {
      command: 'npm run dev',
      url: 'http://localhost:5173',
      reuseExistingServer: !process.env.CI,
      timeout: 120_000,
    },
  ],
});
```

- [ ] **Step 2: Write the login E2E scenarios (spec scenarios 1–4)**

Create `frontend/e2e/login.spec.ts`:

```ts
import { expect, test } from '@playwright/test';

const VALID_USERNAME = 'tonyl';
const VALID_PASSWORD = 'register';

test.describe('login', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/login');
  });

  // Scenario 1
  test('valid credentials land on the patient list', async ({ page }) => {
    await page.getByLabel('Username').fill(VALID_USERNAME);
    await page.getByLabel('Password').fill(VALID_PASSWORD);
    await page.getByRole('button', { name: 'Sign in' }).click();

    await expect(page).toHaveURL('/patients');
    await expect(page.getByRole('heading', { name: 'Patients' })).toBeVisible();
  });

  // Scenario 2
  test('a wrong username shows the generic error and stays on the login page', async ({ page }) => {
    await page.getByLabel('Username').fill('not-tonyl');
    await page.getByLabel('Password').fill(VALID_PASSWORD);
    await page.getByRole('button', { name: 'Sign in' }).click();

    await expect(page.getByTestId('login-error')).toHaveText('Invalid username or password');
    await expect(page).toHaveURL('/login');
  });

  // Scenario 3
  test('a wrong password shows the generic error and stays on the login page', async ({ page }) => {
    await page.getByLabel('Username').fill(VALID_USERNAME);
    await page.getByLabel('Password').fill('not-register');
    await page.getByRole('button', { name: 'Sign in' }).click();

    await expect(page.getByTestId('login-error')).toHaveText('Invalid username or password');
    await expect(page).toHaveURL('/login');
  });

  // Scenario 4
  test('an empty form shows inline validation and sends no login request', async ({ page }) => {
    let loginRequests = 0;
    await page.route('**/api/auth/login', async (route) => {
      loginRequests += 1;
      await route.continue();
    });

    await page.getByRole('button', { name: 'Sign in' }).click();

    await expect(page.getByTestId('username-error')).toHaveText('Username is required');
    await expect(page.getByTestId('password-error')).toHaveText('Password is required');
    await expect(page.getByTestId('login-error')).toHaveCount(0);
    expect(loginRequests).toBe(0);
  });

  test('a missing password alone shows only the password error and sends no request', async ({
    page,
  }) => {
    let loginRequests = 0;
    await page.route('**/api/auth/login', async (route) => {
      loginRequests += 1;
      await route.continue();
    });

    await page.getByLabel('Username').fill(VALID_USERNAME);
    await page.getByRole('button', { name: 'Sign in' }).click();

    await expect(page.getByTestId('password-error')).toHaveText('Password is required');
    await expect(page.getByTestId('username-error')).toHaveCount(0);
    expect(loginRequests).toBe(0);
  });
});
```

- [ ] **Step 3: Write the session E2E scenarios (spec scenarios 5–6)**

Create `frontend/e2e/session.spec.ts`:

```ts
import { expect, test } from '@playwright/test';

const TOKEN_STORAGE_KEY = 'patientRegistration.token';

test.describe('session handling', () => {
  // Scenario 5
  test('visiting a protected page while logged out redirects to login', async ({ page }) => {
    await page.goto('/patients');

    await expect(page).toHaveURL('/login');
    await expect(page.getByRole('button', { name: 'Sign in' })).toBeVisible();
  });

  test('visiting a protected detail page while logged out redirects to login', async ({ page }) => {
    await page.goto('/patients/00000000-0000-0000-0000-000000000001');

    await expect(page).toHaveURL('/login');
  });

  // Scenario 6 — the global 401 interceptor.
  //
  // A no-longer-valid token is seeded directly into localStorage instead of waiting out
  // the real 5-minute expiry, which would make this test take over five minutes. What is
  // under test here is the FRONTEND's reaction to a 401 on an already-authenticated page;
  // the Api's own lifetime validation is covered deterministically by the
  // "An_expired_token_returns_401" case in PatientsControllerTests.
  test('a rejected token on a protected page clears the session and redirects to login', async ({
    page,
  }) => {
    await page.addInitScript(
      ([key, value]) => {
        window.localStorage.setItem(key, value);
      },
      [TOKEN_STORAGE_KEY, 'eyJhbGciOiJIUzI1NiJ9.expired-and-unsigned.payload'],
    );

    await page.goto('/patients');

    await expect(page).toHaveURL('/login');
    const storedToken = await page.evaluate((key) => window.localStorage.getItem(key), TOKEN_STORAGE_KEY);
    expect(storedToken).toBeNull();
  });

  test('signing out clears the session and returns to login', async ({ page }) => {
    await page.goto('/login');
    await page.getByLabel('Username').fill('tonyl');
    await page.getByLabel('Password').fill('register');
    await page.getByRole('button', { name: 'Sign in' }).click();
    await expect(page).toHaveURL('/patients');

    await page.getByTestId('logout-button').click();

    await expect(page).toHaveURL('/login');
    const storedToken = await page.evaluate((key) => window.localStorage.getItem(key), TOKEN_STORAGE_KEY);
    expect(storedToken).toBeNull();
  });

  test('a registered patient survives a page refresh while signed in', async ({ page }) => {
    await page.goto('/login');
    await page.getByLabel('Username').fill('tonyl');
    await page.getByLabel('Password').fill('register');
    await page.getByRole('button', { name: 'Sign in' }).click();
    await expect(page).toHaveURL('/patients');

    await page.reload();

    // Still on /patients, not bounced to /login — the token survived in localStorage.
    await expect(page).toHaveURL('/patients');
    await expect(page.getByRole('heading', { name: 'Patients' })).toBeVisible();
  });
});
```

- [ ] **Step 4: Run the E2E suite**

```powershell
cd C:\Users\tonyy\OneDrive\Documents\GitHub\PatientRegistration\frontend
npx playwright test
```

Expected: PASS — all scenarios green. Playwright starts both servers itself. If the Api server fails to start, check that `src/PatientRegistration.Api/appsettings.Development.json` exists with a `Jwt:Key` of at least 32 characters (Task 5, Step 2).

- [ ] **Step 5: Write the README**

Create `README.md`:

```markdown
# Patient Registration

A basic patient registration app built to practice QA testing and automation: a .NET 8
DDD backend behind a JWT login, and a React + TypeScript frontend, with tests at the
unit, API, component, and E2E layers.

- Design spec: `docs/superpowers/specs/2026-10-23-patient-registration-design.md`
- Implementation plan: `docs/superpowers/plans/2026-10-23-patient-registration.md`

## Prerequisites

- .NET 8 SDK
- Node.js 20+
- `dotnet-ef` CLI: `dotnet tool install --global dotnet-ef --version 8.0.11`

## First-time setup

1. Create the local secrets file (it is gitignored and deliberately not committed):

   ```powershell
   Copy-Item src/PatientRegistration.Api/appsettings.Development.json.example `
             src/PatientRegistration.Api/appsettings.Development.json
   ```

2. Generate a JWT signing key and paste it into `Jwt:Key` in that new file:

   ```powershell
   [Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
   ```

3. Trust the local HTTPS development certificate:

   ```powershell
   dotnet dev-certs https --trust
   ```

4. Install frontend dependencies and the Playwright browser:

   ```powershell
   cd frontend
   npm install
   npx playwright install chromium
   ```

## Running the app

Backend (`https://localhost:7080`, Swagger at `https://localhost:7080/swagger`):

```powershell
dotnet run --project src/PatientRegistration.Api
```

Frontend (`http://localhost:5173`):

```powershell
cd frontend
npm run dev
```

Sign in with username `tonyl`, password `register`. These are hardcoded demo credentials
read from `Auth:Username` / `Auth:Password` — there is no user store and no sign-up.

## Running the tests

| Layer | Command |
|---|---|
| Domain + application unit tests, EF Core/SQLite round trip, API integration tests | `dotnet test` |
| Frontend component tests (Vitest + React Testing Library) | `cd frontend; npm test` |
| End-to-end tests (Playwright — starts both servers itself) | `cd frontend; npm run test:e2e` |

## API

| Method | Route | Auth | Notes |
|---|---|---|---|
| `POST` | `/api/auth/login` | none | `{ username, password }` → `{ token }`, or 401 `Invalid username or password` |
| `POST` | `/api/patients` | bearer | Registers a patient → 201 |
| `GET` | `/api/patients` | bearer | Lists patients |
| `GET` | `/api/patients/{id}` | bearer | One patient, or 404 |

Tokens expire after 5 minutes and there is no refresh flow — that is the whole session
model. All error bodies are `ProblemDetails`.

## Architecture

```
src/PatientRegistration.Domain          no project references; Patient aggregate + value objects
src/PatientRegistration.Application     use-case handlers; depends on Domain only
src/PatientRegistration.Infrastructure  EF Core + SQLite; implements the Domain's repository port
src/PatientRegistration.Api             controllers, JWT auth, CORS, Swagger, DI wiring
frontend/                               Vite + React + TypeScript; talks to the Api over HTTP only
```

Auth lives entirely in the Api layer — there is no `User` in the domain, because login
carries no business invariant.
```

- [ ] **Step 6: Run everything one final time**

```powershell
cd C:\Users\tonyy\OneDrive\Documents\GitHub\PatientRegistration
dotnet test
cd frontend
npm test
npx playwright test
```

Expected: all three suites PASS.

- [ ] **Step 7: Confirm no secret was ever committed**

```powershell
cd C:\Users\tonyy\OneDrive\Documents\GitHub\PatientRegistration
git log --all --name-only --pretty=format: | Sort-Object -Unique | Select-String "appsettings.Development.json"
```

Expected: only `appsettings.Development.json.example` appears. If the real file shows up, stop and remove it from history before pushing anywhere.

- [ ] **Step 8: Commit**

```powershell
git add .
git commit -m "test: add Playwright end-to-end suite and project README"
```

---

## Self-Review

**1. Spec coverage**

| Spec requirement | Task |
|---|---|
| .NET 8 / EF Core 8 floor | Global Constraints; Tasks 1, 4, 5 |
| Solution layout (4 src projects, 3 test projects, `frontend/`) | Tasks 1, 3, 4, 5, 7 |
| `Patient` aggregate, `Register` factory, fail-fast validation | Task 2 |
| Three `record` value objects + their invariants | Task 1 |
| `IPatientRepository` owned by Domain | Task 2 |
| Three Application handlers, DTOs, no domain types outward | Task 3 |
| `CancellationToken` threaded end to end | Tasks 2, 3 (incl. a test asserting it), 6 |
| `DbContext` owned-type mapping, `PatientRepository`, SQLite, migrations applied at startup | Task 4 (mapping/migration), Task 5 (`Program.cs` `Migrate()`) |
| EF Core/SQLite round-trip test | Task 4 |
| `AuthController`, hardcoded creds from config, generic 401 message | Task 5 |
| JWT via `System.IdentityModel.Tokens.Jwt`, 5-minute expiry | Task 5 |
| Secret handling: gitignored `appsettings.Development.json` + committed `.example` | Tasks 1, 5 (incl. two verification steps) |
| `AddJwtBearer`, `[Authorize]` on all patient actions | Tasks 5, 6 |
| CORS for `http://localhost:5173` | Task 5 |
| Three patient endpoints with correct status codes | Task 6 |
| `DomainValidationException` → 400 `ProblemDetails`; other errors → 500, no stack traces | Task 6 |
| `UseHttpsRedirection()`, Swagger with bearer button | Task 5 |
| Domain tests, Application tests, Api tests (auth cases + 401 without token) | Tasks 1, 2, 3, 5, 6 |
| Four frontend pages, `RequireAuth` | Tasks 7, 8 |
| `AuthContext` with `localStorage` mirroring, `login`/`logout` | Task 7 |
| `fetch` wrapper with bearer attachment + global 401 interceptor | Task 7 |
| Login form validation, `data-testid="login-error"` | Task 7 |
| Invalid-login scenarios (wrong username/password, empty fields) | Tasks 5, 7, 9 |
| Vitest + RTL component tests | Tasks 7, 8 |
| Playwright scenarios 1–6 | Task 9 |

No gaps. Two deliberate deviations, both recorded in-plan: auth is built before the patients endpoints (avoids the test churn the spec itself warns about), and E2E scenario 6 seeds a rejected token rather than idling for five minutes, with the Api's real lifetime validation covered instead by a dedicated `An_expired_token_returns_401` test.

**2. Placeholder scan**

Every code step contains complete, runnable content. The only intentional fill-in-the-blank is the generated JWT signing key in Task 5 Step 2, which cannot be pre-written precisely because it must not live in a committed file — the step supplies the exact command that generates it.

**3. Type consistency**

Checked across tasks: `Patient.Register(PatientName, DateOnly, Sex, ContactInfo, Address)` is called identically in Tasks 2, 3, and 4. `IPatientRepository`'s three signatures match between Task 2's interface, Task 3's fake, and Task 4's implementation. `HandleAsync` is the handler method name everywhere (Tasks 3, 6). `PatientResponse.Sex` is a `string` in Task 3 and asserted as `"Female"` in Tasks 3 and 6. `PatientRegistrationApiFactory`'s constants (`ValidUsername`, `ValidPassword`, `JwtKey`, `JwtIssuer`, `JwtAudience`) are defined in Task 5 and consumed in Task 6. `apiRequest`/`ApiError`/`setUnauthorizedHandler`/`readStoredToken`/`writeStoredToken`/`clearStoredToken` are defined in Task 7's `client.ts` and used consistently in `auth.ts`, `patients.ts`, and `AuthContext.tsx`. `AuthContextValue`'s four members match between Task 7's definition and both test files (Tasks 7, 8). `TOKEN_STORAGE_KEY`'s value `'patientRegistration.token'` matches the literal used in Task 9's Playwright specs. The `data-testid` hooks created in Tasks 7–8 (`login-error`, `username-error`, `password-error`, `logout-button`, `patient-list`, `patient-row`, `empty-patient-list`, `register-error`, `patient-detail`) match those asserted in Task 9.
