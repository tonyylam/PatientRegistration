# Week 1 reflection: Testing foundations and test design

This is a draft written by Claude from the week's files. **Edit the answers into your own words**, especially questions 2 and 4, because only you know how the week actually went.

## 1. What did I learn?

- The test levels are tools with different costs. The same risk can often be caught at several levels, and the skill is choosing the cheapest one that can find it.
- A good test case starts from the requirement, not the code. Writing the contact-rule cases showed gaps in the requirement itself (no phone format, no length limits, "basic email" undefined).
- Risk scores force a ranking. Silent failures (hard to detect) outrank loud ones, even if the loud ones feel worse.
- A bug report is only useful if a stranger can reproduce it. Separating symptom from suspected cause keeps it honest.

## 2. What failed and why?

- **Draft mistakes.** While drafting the week's files, several first versions had mistakes: a wrong test-count total, a coverage note that disagreed with the real test file, an unsorted risk table, and a wrong token timestamp. Each was caught only by re-checking against the source. The lesson is to verify numbers and claims before publishing. *(Replace this with a failure of your own if you have one.)*
- **Possible defect found by reading.** The date-of-birth check compares with the UTC date, which may reject a valid "today" in time zones ahead of UTC. It is not verified yet.

## 3. What evidence can I show in an interview?

- A test-level map with a defect each level would catch, plus honest gaps (`test-level-map.md`).
- Ten test cases and a decision table for one rule, with open requirement questions (`test-cases-contact-rule.md`).
- A scored risk matrix with a "what I would not test first" section (`risk-matrix-eligibility.md`).
- Three structured bug reports with severity and priority reasoning (`bug-reports.md`).
- A one-to-two page test strategy tied to a real working app with 72 tests (`test-strategy.md`).

## 4. What should I improve next week?

- Week 2 starts C# unit testing with xUnit. Turn the Day 2 cases that have no test (TC3, TC9, TC10) into parameterized tests.
- Check the UTC date question by writing a test that fails, then decide what the rule should be.
- Practise explaining the strategy out loud in under two minutes, since the workbook is aimed at interview readiness.
- Be careful that the documents describe things I understand and can defend, not just things that read well.
