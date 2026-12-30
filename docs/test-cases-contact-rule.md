# Test cases: contact information rule

Rule under test (design spec, `ContactInfo`): a patient must have at least one contact method (phone number or email). An email, if present, must match a basic email format. Phone has no format rule.

Techniques used: equivalence partitioning (EP) and boundary-value analysis (BVA).

## Test cases

| ID | Phone | Email | Expected result | Technique |
|---|---|---|---|---|
| TC1 | `555-0100` | null | Accepted | EP: phone only |
| TC2 | null | `ada@example.com` | Accepted | EP: email only |
| TC3 | `555-0100` | `ada@example.com` | Accepted | EP: both present |
| TC4 | null | null | Rejected: "At least one contact method (phone number or email) is required." | EP: neither present |
| TC5 | `""` | `""` | Rejected, same message as TC4 | BVA: empty string vs null |
| TC6 | `"   "` | null | Rejected, same message as TC4 | BVA: whitespace-only counts as absent |
| TC7 | null | `not-an-email` | Rejected: "Email is not a valid email address." | EP: invalid email (no `@`) |
| TC8 | null | `ada@example` | Rejected: "Email is not a valid email address." | BVA: just short of valid (no dot after `@`) |
| TC9 | null | `a@b.c` | Accepted | BVA: shortest string that passes the format check |
| TC10 | `555-0100` | `bad-email` | Rejected: "Email is not a valid email address." | EP: a valid phone does not excuse an invalid email |

## Decision table

Conditions: **P** = phone present (non-blank), **E** = email present (non-blank), **V** = email format valid.

| Rule | P | E | V | Outcome |
|---|---|---|---|---|
| 1 | no | no | n/a | Rejected: no contact method |
| 2 | no | yes | yes | Accepted |
| 3 | no | yes | no | Rejected: invalid email |
| 4 | yes | no | n/a | Accepted |
| 5 | yes | yes | yes | Accepted |
| 6 | yes | yes | no | Rejected: invalid email |

Eight combinations of three conditions collapse to six rules, because V has no meaning when there is no email. Rules 1 and 4 each stand in for two combinations.

Coverage: TC4/5/6 → rule 1, TC2/9 → rule 2, TC7/8 → rule 3, TC1 → rule 4, TC3 → rule 5, TC10 → rule 6.

## Missing or unclear requirements

1. **Phone format:** any non-blank text is accepted, so `abc` is a valid phone number. Is that intended?
2. **Length limits:** neither phone nor email has a maximum length. A very long value is accepted by the domain (the database may impose its own limit).
3. **"Basic email format" is undefined:** the code uses "something, `@`, something, `.`, something". That accepts `a@b.c` and rejects `ada@localhost`. The spec should say which is wanted.
4. **Whitespace around values:** `" ada@example.com "` fails the format check because of the spaces, and nothing says whether to trim first. A phone number with spaces is stored as typed.
5. **Message when both are bad:** if the phone is blank and the email is malformed, only the email message is returned (fail-fast). The spec does not say whether all problems should be reported together.
6. **Duplicate contact details:** nothing says whether two patients may share a phone or email (for example, family members). See the duplicate-patient gap in `test-level-map.md`.

## Existing automated coverage

`tests/PatientRegistration.Domain.Tests/ContactInfoTests.cs` covers TC1, TC2, TC4, TC5 and TC7. TC8 is covered by `missing@dot`. TC6 is only covered with a blank email as well (`"   "`, `"   "`), not with an email of null. TC3, TC9 and TC10 have no direct test, so they are candidates for new tests in Week 2, as is a decision on items 1–4 above.

(I did not run those tests to confirm they pass. This mapping is from reading the test file.)
