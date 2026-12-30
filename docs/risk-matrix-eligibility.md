# Risk matrix: insurance eligibility check (fictional workflow)

This is a fictional workflow, used to practise risk-based testing. All data is synthetic.

## Workflow

1. A front-desk user searches for a registered patient.
2. The user enters a date of service.
3. The system sends the patient's insurance details and the date to an insurer's eligibility service.
4. The insurer replies. The system shows **Eligible**, **Not eligible** or **Unknown** (for example if the insurer is unreachable).
5. The user continues scheduling or billing based on the result. The result is stored with the visit.

## Scoring

Likelihood (L), Impact (I) and Detectability (D) are each scored 1 to 5.

- **L:** 1 = rare, 5 = very likely.
- **I:** 1 = cosmetic, 5 = patient harm or serious financial or legal damage.
- **D:** 1 = obvious straight away, 5 = silent (nobody would notice until the damage is done).

**Score = L × I × D** (maximum 125). The scores are judgement calls made without production data, and are a starting point for discussion rather than measurements.

## Risk matrix (sorted by score)

| ID | Risk | L | I | D | Score | Who is affected | Test priority |
|---|---|---|---|---|---|---|---|
| R1 | The wrong patient is matched, so another person's coverage is shown | 3 | 5 | 5 | 75 | Patient, provider | First |
| R2 | Insurer unavailable or times out, and the system shows "Eligible" by default | 3 | 5 | 4 | 60 | Provider, patient (surprise bill) | First |
| R3 | Coverage that ended yesterday is reported as eligible (end-date boundary wrong) | 3 | 4 | 4 | 48 | Provider, patient | First |
| R4 | A stale cached answer is shown after coverage changed | 3 | 4 | 4 | 48 | Provider, patient | First |
| R5 | Patient identifiers or coverage details are written to logs | 3 | 4 | 3 | 36 | Patient (privacy), organisation (legal) | Next |
| R6 | Duplicate patient records hold different insurance details | 3 | 3 | 4 | 36 | Patient, provider | Next |
| R7 | The date of service shifts a day across a time zone or daylight-saving change | 2 | 4 | 4 | 32 | Provider | Next |
| R8 | The result is stored against the wrong visit | 2 | 4 | 3 | 24 | Provider | Next |
| R9 | A slow response leads staff to skip the check | 3 | 3 | 2 | 18 | Provider | Later |
| R10 | The "Unknown" result is shown in a confusing way, so staff misread it | 3 | 2 | 2 | 12 | Staff | Later |
| R11 | Layout or wording problems on the result screen | 2 | 1 | 1 | 2 | Staff | Later |

Priorities: **First** is a score of 45 or more, **Next** is 20 to 44, and **Later** is below 20.

## Test priorities

**First (high risk):**
- R1: automated tests that matching never returns a record unless identity fields agree, and an end-to-end check that the displayed patient matches the searched one.
- R2: tests where the insurer returns an error, times out or sends malformed data. Expected result is always "Unknown", never "Eligible".
- R3: boundary tests on coverage start and end dates (day before, on, day after), using the same method as the Day 2 contact-rule cases.
- R4: tests that a changed coverage is not hidden by a cached response, and that cache age is defined.

**Next:** a log inspection for patient identifiers (R5), a duplicate-patient scenario (R6), time-zone and daylight-saving date cases (R7), and a check that the stored result links to the right visit (R8).

**Later:** performance under slow responses, the wording of the Unknown message, and layout checks.

## What I would not test first, and why

- **R11 (layout and wording):** a bad layout is annoying, but staff will report it and it can't harm a patient. A screenshot review during exploratory testing is enough.
- **R10 (confusing "Unknown"):** worth fixing, but better handled through usability review after R2 guarantees "Unknown" is shown at all.
- **R9 (slow responses):** performance testing needs a realistic environment, so it comes after the functional safeguards.
- **Rare combinations** (for example, a leap-day service date with a time-zone shift): covered by R7 once the basic date handling is proven.

Leaving these for later is a decision to accept a small risk, which should be written down and agreed with the product owner.

## Links to earlier work

- R3 uses the boundary-value method from `test-cases-contact-rule.md` (test the day before, the day of and the day after an edge).
- R1 and R6 build on the wrong-patient and duplicate-patient risks in `test-level-map.md` (the reflection answers and the Gaps section).

## Assumptions and open questions

- The scores are subjective. In a real project they would be agreed with clinicians, billing staff and the product owner.
- The matrix assumes there is no existing monitoring on the insurer link. If there is, detectability scores for R2 and R4 would be lower.
- Whether a cached eligibility answer is allowed at all (R4) is a requirements question, not a testing one.
