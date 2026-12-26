# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 9f406bd9e98c40cc9ad59f16a5a3e8ce36288eb1..7858192c1962575cf9810d829c0c59813fa4edc7
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 2 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/timewarp-dev-tools-test-support/browser-host.cs:17

Opportunity. The free port is chosen too early. BaseUri is a property initializer, so FreePort() binds and releases a port when BrowserHost is constructed. StartAsync then restores the fixture and builds the host in Release before anything listens on it. The old copies called FreePort() after the host build, and in most suites right before DotNet.Run. Trigger (produced): another process takes the port during the restore and build, for example a second walk's browser suite or a NuGet connection, since the port comes from the ephemeral range. Impact: the host exits early with an address-in-use error and the suite fails at random; the window grew from almost nothing to the length of a build, for all ten browser suites. Fix: make BaseUri settable privately and assign it in StartAsync after the build succeeds, just before DotNet.Run. Recurrence: this is now the only place that picks a port, so the one fix covers every suite.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/timewarp-dev-tools-tests/dependency-rules.references.cs:5

Opportunity. The dependency test does not run on its own, although the card says to keep each file runnable on its own. It reads obj/project.assets.json for seven source projects, but its only #:project line is test support, which reaches abstractions, shell, state and repo-explorer. Nothing in the file restores hosting, diagrams or host. The two graph tests it replaces each had a #:project line for the project they read, so their restore output was always current. Trigger (produced): run the file alone in a fresh worktree and it fails with 'Build the solution first'; or edit the host, diagrams or hosting project file and run it alone, and it checks the old graph and can pass on a forbidden reference. CI is not affected because it builds the solution first. Fix: restore timewarp-dev-tools.slnx at the start of the test with DotNet.Restore() from Amuru, as BrowserHost does for its fixture, assert success, and drop the build-first message. Update the note in work.md that says the test needs a prior solution build. Recurrence: a test that produces its own input cannot read a stale one.

### M3 — Severity: nit — Status: open

- Axis: general
- Location: tests/timewarp-dev-tools-test-support/dependency-rules.cs:2

Violation. A rename replaced a word inside a comment. The Purpose region reads 'consistent across assembly and restoreCommandOutput checks'. Trigger (produced): anyone reading the file for its purpose. Impact: the stated purpose makes no sense, and Purpose regions are the intent source in this repo. Fix: write 'consistent across the compiled assembly and restore graph checks'. In the same pass, correct the Design region of tests/timewarp-dev-tools-tests/standalone-host.browser.cs: it says SetupOnce builds and starts the host and then restores the fixture, but the shared host now restores the fixture first. Recurrence: none worth adding; this is a one-off edit slip.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: tests/timewarp-dev-tools-tests/diagrams-host.browser.cs:36

Opportunity. Using lines that only the deleted copies needed are still there. By text search, 'using System.Net;' has no remaining use in any of the ten *.browser.cs files; it served HttpStatusCode and IPAddress in the removed wait and port methods. 'using System.Collections.Immutable;', 'using Microsoft.CodeAnalysis;' and 'using Microsoft.CodeAnalysis.Text;' also look unused in diagram-catalog.build.cs, diagram-catalog.reread.cs, diagrams-plugin.render.cs, diagrams-sidebar.render.cs, diagrams-related-links.render.cs and diagrams-deep-links.render.cs, where the repository loaders were removed. Impact: leftover noise that suggests these files still do socket or Roslyn work. Fix: delete them and let the build confirm each one. Recurrence: IDE0005 would flag unused usings if the repo chose to enforce it; that is not part of this card.

## Reviewer summary

Round 1 review of 7858192 found no bugs. Four small findings are open: two suggestions and two nits.

The change does what the card asks. Browser host startup, RoutedPage, the bUnit context, the repository loaders, the repository root lookup, AddProject and the State test server now live in the shared test support project. The copies the card counted are gone from the test files. I compared each suite with its old copy. Environment values, fixture folders, scrollbar choice, wait times and selectors are preserved, and no assertion was loosened. The one test that moved to asynchronous waits keeps its 30-second limit and its expectations. The four leftovers in RR-tests-06 are fixed as listed.

The dependency test covers I1, I2, I4, I6, I8 and the host's allowed plugins. The three text tests and the second graph reader are deleted as the card directs, and both compiled-assembly checks remain. One effect of that deletion: no test now asserts that the standalone host has IsPackable false. The project file still sets it.

What to fix:
- M1: the browser host picks its free port before the restore and Release build, where most old copies picked it just before launch.
- M2: the dependency test reads restore output that its own file does not produce, so run alone it fails on a fresh worktree or can check an old graph.
- M3: a search-and-replace garbled a Purpose comment, and one Design comment gives the old startup order.
- M4: unused using lines were left behind by the move.

I ran no build, test or audit. The recorded results list 45 files and 263 passing cases, and those counts add up. They were run file by file, with no full `dev test` run recorded, so CI will be the first run of the whole collection. The branch is 21 commits behind master. It merges without text conflicts, and the master test changes I read use only members the shared RoutedPage still provides, but the merged tree has not been built.

The goal restatement matches the task, so there is no misread to record. I added the round 1 status to Results in work.md.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
