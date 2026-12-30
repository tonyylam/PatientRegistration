# Week 2 notes: C# unit testing with xUnit

This is a draft written by Claude from the week's work. **Edit the reflection into your own words**, especially the "what failed" and "what to improve" answers.

## What I did

| Day | Topic | Result |
|---|---|---|
| 1 | Test project and repeatable command | `dotnet test` from the repo root runs all three .NET test projects. README documents the command and expected counts. |
| 2 | Assertions and naming | Added direct tests for contact-rule cases TC3, TC9 and TC10, with Arrange-Act-Assert and names that state the expected behavior. |
| 3 | Parameterized tests | Date-of-birth rule covered by `[Theory]` rows (valid, invalid, boundary) using day offsets, because `[InlineData]` only accepts compile-time constants. |
| 4 | Isolation and dependency injection | `Patient.Register` and `RegisterPatientHandler` take an injected `TimeProvider`. Tests use `FakeTimeProvider` to freeze time. Added tests proving handlers let a repository failure propagate. |
| 5 | Test quality review | Expanded `ContactInfoTests` to 16 tests, including characterization tests for behavior the spec does not yet decide (whitespace around an email, non-numeric phone text). |

## Repeated runs

I ran `dotnet test --no-build` 20 times in a row on a local machine.

- Every run gave the same result: Domain 42 passed, Application 16 passed, Api 23 passed, 0 failed, 0 skipped. That is 81 .NET tests per run.
- The frontend component tests and the Playwright end-to-end tests were not part of this check.
- **What this does and does not show.** Twenty identical passes did not find a problem. It does not prove the suite is deterministic: a failure that happens rarely, only at certain times of day, or only in a different time zone could still be there.

## Sources of nondeterminism

Found by searching the test projects for clocks, random values, shared files and static state.

| Source | Where | Status |
|---|---|---|
| Real clock | Domain and handler tests | **Fixed.** Time is injected and frozen, so these tests give the same result on any date, including at the midnight boundary. |
| Real clock | Api tests: token creation (`AuthControllerTests`, `PatientsControllerTests`) and a future date of birth (`PatientsControllerTests`, "tomorrow") | **Still there.** The test and the server both read the real system clock. The token tests use margins of 30 seconds and 10 minutes, so they are safe. The "tomorrow" test could fail if the clock crosses midnight UTC between the test computing the date and the server checking it. The window is a few milliseconds a day, so the risk is very small but not zero. |
| Random IDs | `Guid.NewGuid()` for "patient not found" lookups, and in patient creation | **Safe.** Collisions are not realistic, and tests only assert that IDs differ or that an unknown ID returns nothing. |
| Shared database | Sqlite tests use `DataSource=:memory:` with a connection per test, and the migration test uses a temp file named with a new GUID | **Isolated.** xUnit creates a new test class instance for each test, so no database is shared. I did not check whether the temp files are deleted. |
| Parallel execution | xUnit runs test classes in parallel, and there is no custom xUnit configuration | **No shared mutable state found** in the test projects. |
| Shared `FakeTimeProvider` | `static readonly Clock` in `PatientTests` and `PatientHandlerTests` | **Watch.** It is safe today because no test moves the clock. A `FakeTimeProvider` is mutable, so a future test that calls `Advance` or `SetUtcNow` on the shared instance would leak into other tests. Such a test should create its own clock, as the midnight tests already do. |
| Machine time zone and culture | Not checked | Not known to matter. The code works in UTC and the tests use fixed dates. |

## Reflection

1. **What did I learn?**
   - A test should check one behavior, and its name should say which one. Renaming a test to something vaguer made it worse.
   - Parameterized tests remove duplication, but only when the rows share one assertion. Computed values such as dates cannot go in `[InlineData]`.
   - Hidden dependencies, especially the clock, make tests non-deterministic. Injecting an abstraction and using a fake fixes that, and makes edge cases like "one second before midnight" testable.
   - Some tests document behavior nobody has decided on yet. Marking them as characterization tests keeps them from being mistaken for requirements.

2. **What failed and why?** *(Replace with your own account if you prefer.)*
   - `[InlineData(DateOnly.FromDateTime(DateTime.Today...))]` did not compile (`CS0182`), because attribute arguments must be constants.
   - Using `DateTime.Today` in tests while the code compared against `DateTime.UtcNow` would have failed for part of every day in most time zones.
   - A handler test built its date from the real clock while the handler used the frozen one. It passed only because the dates happened to match that day. It was fixed during the Day 4 work.
   - Several of my own first drafts (counts, names) needed correcting after checking against the source.

3. **What evidence can I show in an interview?**
   - A clock-injection refactor with before/after tests, including midnight boundary cases (`PatientTests.cs`).
   - Parameterized tests for valid, invalid and boundary inputs (`PatientTests.cs`, `ContactInfoTests.cs`).
   - A test double that simulates a failing dependency (`FailingPatientRepository.cs`).
   - This note: a repeated-run check that states what it does not prove, and a list of remaining nondeterminism.

4. **What should I improve next week?**
   - Week 3 covers test doubles in more depth. Practise choosing between a stub, a fake and a mock for each dependency, and explaining the choice.
   - Inject the clock into the API tests (or the token service) so they stop reading the real time.
   - Decide the open contact-rule questions (phone format, whitespace, length limits) and turn the characterization tests into real requirements.
   - Practise explaining the clock refactor out loud in under two minutes.
