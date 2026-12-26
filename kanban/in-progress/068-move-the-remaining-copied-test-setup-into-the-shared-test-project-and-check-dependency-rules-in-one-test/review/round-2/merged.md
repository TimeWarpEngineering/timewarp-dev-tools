# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 7858192c1962575cf9810d829c0c59813fa4edc7..ec698af00d266d081249ec53e7218b45c7870b69
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/timewarp-dev-tools-test-support/browser-host.cs:48

Opportunity. The free port was chosen when BrowserHost was constructed, before the fixture restore and the Release build, so another process could take it (produced trigger). Fixed: BaseUri now has a private setter and StartAsync assigns it after the build succeeds, just before DotNet.Run. Every suite reads BaseUri only after StartAsync.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/timewarp-dev-tools-tests/dependency-rules.references.cs:38

Opportunity. The dependency test read restore output that its own file did not produce, so run alone it could fail or check an old graph (produced trigger). Fixed: the test restores timewarp-dev-tools.slnx through Amuru and asserts success before it reads the graphs. The solution lists all seven source projects, and the note in work.md is updated.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: tests/timewarp-dev-tools-test-support/dependency-rules.cs:2

Violation. A rename garbled the Purpose comment, and the Design region of standalone-host.browser.cs gave the old startup order. Fixed: the Purpose now names the compiled assembly and restore graph checks, and the Design region says the fixture is restored before the host is built and started, which matches BrowserHost.StartAsync.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: tests/timewarp-dev-tools-tests/diagrams-host.browser.cs:35

Opportunity. Using lines that only the deleted copies needed were left behind. Fixed: System.Net is gone from all ten browser tests, and System.Collections.Immutable, Microsoft.CodeAnalysis and Microsoft.CodeAnalysis.Text are gone from the six diagram tests. A text search finds no remaining use of their types in those files, and the recorded build passed.

## Reviewer summary

Round 2 review of ec698af: all four round 1 findings are fixed, and I found nothing new. The disposition is clean.

I reviewed the fix delta since 7858192, which touches 19 test files and no production code.
- M1: the browser host now picks its port after the fixture restore and the Release build, just before it launches the host.
- M2: the dependency test restores the solution itself, checks that the restore succeeded, and then reads the seven project graphs. All seven source projects are in the solution file.
- M3: the garbled Purpose comment and the standalone host's startup order now read correctly.
- M4: the unused using lines are gone from the ten browser tests and six diagram tests.

No assertion was loosened or removed in the delta.

I ran no build, test or audit. The recorded results show a clean build, 101 passing cases across the 17 changed runfiles, and an audit with no failures. They also show the dependency test recreating a host graph that had been set aside.

Two things remain for CI. No full `dev test` run is recorded, so CI will be the first run of the whole collection. The branch is 34 commits behind master. It merges without text conflicts, and the page helpers that master's newer tests call still exist here, but the merged tree has not been built.

The goal restatement matches the task, so there is no misread to record. I added the round 2 result and the disposition to Results in work.md.
