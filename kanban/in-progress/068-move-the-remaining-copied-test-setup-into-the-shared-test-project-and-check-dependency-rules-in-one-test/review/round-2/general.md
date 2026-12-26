# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 7858192c1962575cf9810d829c0c59813fa4edc7..ec698af00d266d081249ec53e7218b45c7870b69
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-dev-tools-test-support/browser-host.cs:48

Opportunity. The free port was chosen when BrowserHost was constructed, before the fixture restore and the Release build, so another process could take it (produced trigger). Fixed: BaseUri now has a private setter and StartAsync assigns it after the build succeeds, just before DotNet.Run. Every suite reads BaseUri only after StartAsync.

### M2 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-dev-tools-tests/dependency-rules.references.cs:38

Opportunity. The dependency test read restore output that its own file did not produce, so run alone it could fail or check an old graph (produced trigger). Fixed: the test restores timewarp-dev-tools.slnx through Amuru and asserts success before it reads the graphs. The solution lists all seven source projects, and the note in work.md is updated.

### M3 — Severity: nit — Status: fixed

- Location: tests/timewarp-dev-tools-test-support/dependency-rules.cs:2

Violation. A rename garbled the Purpose comment, and the Design region of standalone-host.browser.cs gave the old startup order. Fixed: the Purpose now names the compiled assembly and restore graph checks, and the Design region says the fixture is restored before the host is built and started, which matches BrowserHost.StartAsync.

### M4 — Severity: nit — Status: fixed

- Location: tests/timewarp-dev-tools-tests/diagrams-host.browser.cs:35

Opportunity. Using lines that only the deleted copies needed were left behind. Fixed: System.Net is gone from all ten browser tests, and System.Collections.Immutable, Microsoft.CodeAnalysis and Microsoft.CodeAnalysis.Text are gone from the six diagram tests. A text search finds no remaining use of their types in those files, and the recorded build passed.

## Reviewer notes

Reviewed the fix delta 7858192..ec698af against the four round 1 findings and scanned it for new defects. All four are fixed. I read the port selection and every use of BaseUri, the new restore step and its success check, the solution's project list, the two corrected comments, and the removed using lines. No assertion was weakened. The recorded round 1 fix results cover all 17 changed runfiles, and their counts add up to 101. I also read the test changes that a merge with current master would bring in: there are no text conflicts, and the page helpers those tests call still exist on this branch. I did not build the merged tree. The goal restatement matches the task. No new findings.
