# Bug reports: Patient Registration (hypothetical failures)

These are three **hypothetical** defects, written to practise bug reporting. None was observed or reproduced. They are based on how the app is built (the API, the domain rules and the frontend), and the evidence blocks are **illustrative examples**, not real output. All data is synthetic.

Severity means the impact of the defect. Priority means how soon it should be fixed. They are rated separately.

---

## BUG-001: Patient detail page shows blank fields after the API renames a property

| Field | Content |
|---|---|
| Severity | **High.** Registrars see an empty record and may re-enter the patient, which creates duplicates. |
| Priority | **High.** Core workflow broken, and it is hit on every detail view. |
| Environment | Chrome (latest), Windows 11, frontend dev server on `localhost:5173`, API on `localhost:5000`, fresh SQLite database. Build: the commit that renamed `dateOfBirth` to `birthDate` in the API response. |
| Preconditions | Signed in as the single configured user. One patient registered with synthetic data (Ada Test, born 1990-05-14). |
| Reproducibility | 100% (5 of 5 attempts). |

**Steps**
1. Sign in and open the patient list.
2. Register a patient: first name `Ada`, last name `Test`, date of birth `1990-05-14`, sex `Female`, phone `555-0100`.
3. Submit the form. The patient appears in the list.
4. Click the new patient's name to open the detail page.

**Expected:** the detail page shows the name, date of birth `1990-05-14`, sex, phone and address.

**Actual:** the name shows, but the date of birth row is empty. No error message is shown, and the browser console shows no error.

**Evidence (illustrative):**

Response from `GET /api/patients/{id}`:
```json
{
  "id": "3f2a9c1e-0000-0000-0000-000000000001",
  "name": { "firstName": "Ada", "lastName": "Test" },
  "birthDate": "1990-05-14",
  "sex": "Female"
}
```
The frontend `Patient` type reads `dateOfBirth`, which is missing from the response, so it renders as empty.

**Suspected cause (not confirmed):** the API response property was renamed without updating the frontend type. Each layer's own tests could pass, while only an end-to-end or contract test would catch it. This is the example from `test-level-map.md`.

---

## BUG-002: A newborn registered "today" is rejected as a future date of birth in time zones ahead of UTC

| Field | Content |
|---|---|
| Severity | **High.** A valid registration is blocked, but there is a workaround (use yesterday's date, which is wrong data). |
| Priority | **Medium.** Only affects registrations in the hours when the local date is ahead of the UTC date. It is likely to hit real users every day in some regions. |
| Environment | API on a server clock set to UTC. Browser on a machine set to UTC+10 (for example Brisbane). Local time 08:00 on 2026-12-31, which is 22:00 on 2026-12-30 in UTC. |
| Preconditions | Signed in. Synthetic patient data only. |
| Reproducibility | 100% during the hours when local date and UTC date differ. Does not reproduce at other times. |

**Steps**
1. Set the browser machine's time zone to UTC+10 and the time to 08:00 on 31 December 2026.
2. Sign in and open the register page.
3. Enter first name `Baby`, last name `Test`, date of birth `2026-12-31`, sex `Unspecified`, phone `555-0100`.
4. Submit.

**Expected:** the patient is registered. The date of birth is today's date locally, so it is not in the future.

**Actual:** the form shows "Date of birth cannot be in the future." and nothing is saved.

**Evidence (illustrative):**

```
POST /api/patients   ->  400 Bad Request
{
  "title": "Validation failed",
  "status": 400,
  "detail": "Date of birth cannot be in the future."
}
```
Server date (UTC) is 2026-12-30, and the submitted date of birth is 2026-12-31.

**Suspected cause (not confirmed):** `Patient.Register` compares the date of birth with the UTC date from its injected clock (the system clock in production), so the check uses the server's UTC date rather than the user's local date. Whether "today" should follow the user's location or the server's is a requirements question to raise with the product owner. The existing boundary tests freeze the clock and treat the UTC date as correct, so they would not catch this. `Register_rejects_the_next_date_one_second_before_midnight_utc` records the current behavior: if the rule changes to follow the user's date, that is the test to revisit.

---

## BUG-003: An expired token is still accepted by the patients API

| Field | Content |
|---|---|
| Severity | **High.** Authentication is weaker than designed, and an expired credential keeps working. Patient data is exposed to anyone holding an old token. |
| Priority | **Medium.** Needs a leaked or old token, so exposure is limited. Fix it in the next release, not as an emergency. |
| Environment | API in Development, token lifetime `ExpiryMinutes = 5` in `appsettings.json`. Tool: curl. Build: the commit that removed `ClockSkew = TimeSpan.Zero` from the JWT validation settings. |
| Preconditions | A token obtained from `POST /api/auth/login` using the synthetic test credentials. |
| Reproducibility | 100% (every request in the window). |

**Steps**
1. Log in and save the token. Note the time.
2. Wait 6 minutes (one minute past the 5 minute lifetime).
3. Call `GET /api/patients` with the saved token in the `Authorization: Bearer` header.

**Expected:** `401 Unauthorized`, because the token expired a minute ago.

**Actual:** `200 OK` with the patient list. Requests continue to succeed until about 10 minutes after login.

**Evidence (illustrative):**

```
$ date
Wed Dec 30 10:06:12 2026
$ curl -i -H "Authorization: Bearer <token issued 10:00:12>" http://localhost:5000/api/patients
HTTP/1.1 200 OK
Content-Type: application/json
[...]
```
The decoded token payload shows `"exp": 1798625112` (10:05:12), which is one minute before the request.

**Suspected cause (not confirmed):** the token validation falls back to the framework's default clock skew of 5 minutes, so tokens are honoured for up to 5 minutes after they expire. The current code sets the skew to zero, and the test `A_token_expired_within_the_default_clock_skew_window_still_returns_401` exists to guard that setting.

---

## Notes on these reports

- **Realism:** BUG-001 and BUG-003 are regressions of things the project's tests already guard. BUG-002 is an edge I noticed by reading the code. I have not run it, so treat it as a lead to verify before filing it as a real defect.
- **Severity vs. priority:** BUG-003 shows the difference (high severity, medium priority). BUG-002 shows a medium severity that depends on region.
- **Evidence:** the blocks above are examples of what to capture, including the full request, status code, response body and a time reference for time-sensitive bugs. A real report would use actual output and a screenshot.
