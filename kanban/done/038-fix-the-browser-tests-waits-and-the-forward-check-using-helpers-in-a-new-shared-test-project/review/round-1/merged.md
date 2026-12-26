# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 046a4ca7531c375f35733d05ea368da6e0c7943c..8a9d2c5a242fd78d8ca5e41b11794d82fa65c77b
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

No findings.

## Reviewer summary

Round 1 review of task 038 at 8a9d2c5a2 is clean, with no findings.

Both checklist items are fixed. All 14 default Back and Forward calls now wait for commit and then poll location.pathname through the new shared BrowserWaits helpers. No WaitForURLAsync call remains in the tests. The second Back in the matrix test now also checks the path, which it did not do before. The two substring selection filters are replaced by one exact ToHaveTextAsync check that keeps the 60-second timeout and the visibility check, so "door-parts" can no longer pass as "door". The new test support project holds only these browser helpers, and it is wired into the solution, the collection project and the six standalone files.

I ran no build, tests or audit. The recorded results show a clean build, all six browser files passing when run alone, and an audit with zero failures and three warnings. They do not record a run of the full test collection, so CI is the check for that.

The branch also carries changes the card does not name: the version goes to 1.0.0-beta.10 (beta.9 is already tagged), the skill name in the BannedSymbols message is corrected, and IL2026 and IL3050 are no longer suppressed for the dev CLI. The implementer kept that last edit out of their commit and ran the audit with it set aside; the host's audit commit then included it. The same edit is on the task 037 and 039 branches, so whichever merges later may need a trivial conflict resolved. I noted this and the review disposition in work.md.
