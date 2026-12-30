# Test strategy: Patient Registration

**Summary.** This strategy covers the patient registration workflow: sign in, register a patient, list patients and view one. The biggest risks are wrong or mis-identified patient data and weak authentication, so most testing effort goes into the fast domain and API layers. A small set of browser tests confirms the whole workflow works together. Duplicate-patient detection, contract tests and exploratory testing are known gaps.

## 1. Scope

**In scope:** login with the single configured credential, registering a patient (name, date of birth, sex, contact, address), listing patients, viewing one patient, and session expiry (a 5-minute token).

**Out of scope** (as set out in the design spec): editing or deactivating patients, multiple user accounts, refresh tokens, production deployment and secret storage, and duplicate-patient detection, which is deliberately not built.

## 2. Risks

Ranked using likelihood, impact and detectability, as in `risk-matrix-eligibility.md`. The first two are risks to this app that came out of the Day 1 reflection. The rest apply the same reasoning to this app.

| # | Risk | Why it matters |
|---|---|---|
| 1 | A patient is saved or shown with the wrong data (for example, a field mapped wrongly between the UI, API and database) | Silent, and clinical or billing decisions may rely on it |
| 2 | Authentication is weaker than designed (for example, an expired token is still accepted) | Exposes patient data |
| 3 | Invalid data is accepted (future date of birth, no contact method, malformed email) | Poor data quality enters the record |
| 4 | A valid registration is rejected because of an edge case (for example, "today" near midnight across time zones) | Blocks work. The time-zone case is a lead from `bug-reports.md`, not yet verified |
| 5 | Duplicate records for the same person | Splits a patient's history. Not detected by design |

## 3. Test levels

The numbers are the count of automated test cases as of Week 2 (95 in total). Details are in `test-level-map.md`.

| Level | Tests | Main risks covered | Run with |
|---|---|---|---|
| Unit: domain | 39 | 3, 4 (validation rules) | `dotnet test` |
| Unit: application | 10 | 3 (handlers do not save invalid patients), plus how handlers behave when the repository fails | `dotnet test` |
| Integration: data | 6 | 1 (mapping and migrations against SQLite) | `dotnet test` |
| Integration: API | 23 | 2, 3 (auth, status codes, error shapes) | `dotnet test` |
| Component: UI | 7 | 2 (route guard), 3 (form handling) | `cd frontend; npm test` |
| End-to-end | 10 | 1 (UI, API and database agree) | `cd frontend; npm run test:e2e` |

The suite is roughly a pyramid: the largest group is unit tests (49 of 95, about 52%), and end-to-end is 10 of 95 (about 11%). The aim is to catch each risk at the cheapest level that can reveal it, and keep the browser tests for whole-workflow checks.

**Gaps.** Contract tests (none; API shape is only checked indirectly through end-to-end tests), exploratory testing (nothing documented), accessibility, security scanning beyond auth, and performance.

## 4. Environments

- **Local developer machine:** the main environment for now. SQLite database, API and frontend started locally. Playwright starts both servers itself.
- **CI:** not set up yet. It is planned for Week 10 so that all three commands above run on every push.
- **Production-like:** none, and out of scope for this project.

## 5. Test data

- Synthetic only. No real patient data in tests, logs or screenshots.
- Deterministic: tests build their own data and do not depend on one another.
- Data-layer tests use a real SQLite database. Handler tests use an in-memory fake repository.
- Time-dependent code takes an injected `TimeProvider`, so tests freeze the clock instead of reading the real one. This keeps date tests deterministic, including the midnight edge cases.

## 6. Entry criteria

- The solution builds.
- Frontend dependencies and the Playwright browser are installed.
- The configuration the API needs (credentials and signing key) is in place, as the README describes.

## 7. Exit criteria

A change is ready when all of these hold:
- `dotnet test`, `npm test` and `npm run test:e2e` all pass.
- There are no open high-severity defects, in particular none affecting the top risks (1 and 2).
- Any new business rule has tests at the domain level, and any new endpoint has API tests that cover success, a validation failure and an unauthorised request.
- Known gaps are written down rather than ignored.

## 8. Next steps

- Decide whether "today" should use the user's date or the server's (risk 4). The frozen clock makes this easy to test once the rule is decided.
- Add a contract check so a renamed field fails a fast test instead of only an end-to-end test.
- Run a first exploratory session and record notes.
- Add the three commands to CI (Week 10).
