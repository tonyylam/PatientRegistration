# Test-level map: Patient Registration

Scope: the patient registration workflow (login, register a patient, list patients, view a patient).

## Map

| Level | What it covers in this app | Where it lives | Example test | A defect only this level would catch |
|---|---|---|---|---|
| Unit (domain) | Business rules on `Patient` and its value objects (name, contact, address), with no I/O | `tests/PatientRegistration.Domain.Tests` | `Register_rejects_a_date_of_birth_in_the_future` | A future date of birth is accepted, so a newborn registered a day early gets a nonsense age |
| Unit (application) | Register, get and list handlers against an in-memory fake repository | `tests/PatientRegistration.Application.Tests/PatientHandlerTests.cs` | `Register_does_not_persist_an_invalid_patient` | A handler saves a patient before validation runs, leaving a bad record behind |
| Integration (data) | EF Core mapping and migrations against a real SQLite database | `Application.Tests/PatientRepositorySqliteTests.cs`, `PatientRepositoryMigrationTests.cs` | `Sex_is_persisted_as_its_name_not_its_numeric_value` | Reordering the `Sex` enum silently changes what is stored for existing patients |
| Integration (API) | HTTP endpoints, auth, status codes and error shapes through the real ASP.NET Core pipeline | `tests/PatientRegistration.Api.Tests` | `A_token_expired_within_the_default_clock_skew_window_still_returns_401` | A token that expired a minute ago is still accepted because of the framework's default clock skew |
| Component (UI) | One React page or component in isolation, with the API mocked | `frontend/src/**/*.test.tsx` | `redirects to the login page when no token is present` | The route guard renders protected content for an anonymous user |
| System / end-to-end | The real UI, API and database together in a browser | `frontend/e2e/*.spec.ts` | `a registered patient survives a page refresh while signed in` | The API and UI each pass alone but disagree on a field name, so the detail page shows blanks |
| Acceptance | Does the workflow meet the business need? | Implicit in the E2E specs and the design spec (`docs/superpowers/specs/`) | `valid credentials land on the patient list` | A feature works as coded but not as the registrar actually needs it, for example no way to find a patient by name |
| Regression | Not a level but a purpose: every automated test above guards existing behavior | The whole suite, run with `dotnet test`, `npm test` and `npm run test:e2e` | Any of the above, re-run after a change | A later change to validation breaks login |
| Contract | Agreement between the API and its consumers on request and response shape | None yet | n/a | The API renames `dateOfBirth` and the UI silently shows empty values |
| Exploratory | Unscripted human investigation to find what nobody thought to script | None yet (not documented) | n/a | A usability or data-entry problem no script would think of, such as pasting a name with trailing spaces |

## Gaps

- **Contract tests:** none. The API shape is only checked indirectly, through the E2E tests.
- **Exploratory testing:** nothing documented. A session charter with notes would fill this.
- **Acceptance criteria:** not written as testable statements, so acceptance is only implied by the E2E specs.
- **Risk-based prioritisation:** there is no record of which failures matter most (for example duplicate patients or wrong identity data), so effort isn't ranked by risk.
- **Not covered at any level:** duplicate-patient detection, accessibility, security scanning (beyond auth), and performance.

## Reflection

1. **Fastest vs. most realistic feedback:** unit tests are fastest and E2E tests are most realistic. A single test can't be both, because realism requires starting real components, and that is what makes tests slow.
2. **Most expensive bug to catch late:** a mis-identified patient, where the wrong name, date of birth or contact details are saved or shown (for example a field mapped to the wrong column). Clinical or billing decisions may then be made against the wrong person, and the bad record can spread to other systems before anyone notices. Fixing it means correcting the data, finding what used it, and telling the people affected, which costs far more than fixing the code. The domain and data-mapping tests are the cheapest place to catch it.
3. **Shape of the suite:** 72 tests (counting each `[Fact]`/`[Theory]` and each frontend/E2E test case once, so `[InlineData]` rows are not counted). It is roughly a pyramid, though wide in the middle:

   | Level | Tests |
   |---|---|
   | Unit (domain) | 22 |
   | Unit (application) | 8 |
   | Integration (data) | 6 |
   | Integration (API) | 19 |
   | Component (UI) | 7 |
   | End-to-end | 10 |

   Unit tests are the largest group (30 of 72, about 42%) and the cheapest to run. E2E tests are 10 of 72 (about 14%), and component tests are the smallest group at 7. The API layer (19) is heavy for an app this size. That is reasonable because it holds auth and error-shape rules, but it is worth watching. The top (10 E2E tests) is also a little large for the number of workflows, so some could move down to component tests.
4. **A risk no current test covers:** duplicate or look-alike patients. The design spec deliberately leaves out uniqueness checks, because two people can share a name and date of birth. That was a sound decision, but it means nothing warns a registrar who creates a second record for the same person by accident. Two records for one patient split their history, which is a patient-safety risk in healthcare. No test, and no feature, covers it. A first step would be to write down the acceptance criteria for "possible duplicate" and decide whether the system should warn rather than block.
