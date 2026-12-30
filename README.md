# Patient Registration

A basic patient registration app built to practice QA testing and automation: a .NET 8
DDD backend behind a JWT login, and a React + TypeScript frontend, with tests at the
unit, API, component, and E2E layers.

- Design spec: `docs/superpowers/specs/2026-10-23-patient-registration-design.md`
- Implementation plan: `docs/superpowers/plans/2026-10-23-patient-registration.md`

## Prerequisites

- .NET 8 SDK
- Node.js 20.19+
- `dotnet-ef` CLI (only needed if you plan to add or change EF Core migrations — the
  committed migration applies automatically via `Database.Migrate()` at startup, so it is
  not required just to run the app or its tests): `dotnet tool install --global dotnet-ef --version 8.0.11`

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

   Accept the Windows prompt if one appears. Without this, the browser refuses the Api's
   HTTPS endpoint and every frontend request fails for reasons that look nothing like a
   certificate problem.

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

| Layer | Command | Expected tests (all passing) |
|---|---|---|
| Domain + application unit tests, EF Core/SQLite round trip, API integration tests | `dotnet test` | 78 |
| Frontend component tests (Vitest + React Testing Library) | `cd frontend; npm test` | 7 |
| End-to-end tests (Playwright — starts both servers itself) | `cd frontend; npm run test:e2e` | 10 |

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
