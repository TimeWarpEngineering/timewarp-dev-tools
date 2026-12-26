# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 9f406bd9e98c40cc9ad59f16a5a3e8ce36288eb1..7858192c1962575cf9810d829c0c59813fa4edc7
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: tests/timewarp-dev-tools-test-support/browser-host.cs:17

Opportunity. The free port is chosen too early. BaseUri is a property initializer, so FreePort() binds and releases a port when BrowserHost is constructed. StartAsync then restores the fixture and builds the host in Release before anything listens on it. The old copies called FreePort() after the host build, and in most suites right before DotNet.Run. Trigger (produced): another process takes the port during the restore and build, for example a second walk's browser suite or a NuGet connection, since the port comes from the ephemeral range. Impact: the host exits early with an address-in-use error and the suite fails at random; the window grew from almost nothing to the length of a build, for all ten browser suites. Fix: make BaseUri settable privately and assign it in StartAsync after the build succeeds, just before DotNet.Run. Recurrence: this is now the only place that picks a port, so the one fix covers every suite.

### M2 — Severity: suggestion — Status: open

- Location: tests/timewarp-dev-tools-tests/dependency-rules.references.cs:5

Opportunity. The dependency test does not run on its own, although the card says to keep each file runnable on its own. It reads obj/project.assets.json for seven source projects, but its only #:project line is test support, which reaches abstractions, shell, state and repo-explorer. Nothing in the file restores hosting, diagrams or host. The two graph tests it replaces each had a #:project line for the project they read, so their restore output was always current. Trigger (produced): run the file alone in a fresh worktree and it fails with 'Build the solution first'; or edit the host, diagrams or hosting project file and run it alone, and it checks the old graph and can pass on a forbidden reference. CI is not affected because it builds the solution first. Fix: restore timewarp-dev-tools.slnx at the start of the test with DotNet.Restore() from Amuru, as BrowserHost does for its fixture, assert success, and drop the build-first message. Update the note in work.md that says the test needs a prior solution build. Recurrence: a test that produces its own input cannot read a stale one.

### M3 — Severity: nit — Status: open

- Location: tests/timewarp-dev-tools-test-support/dependency-rules.cs:2

Violation. A rename replaced a word inside a comment. The Purpose region reads 'consistent across assembly and restoreCommandOutput checks'. Trigger (produced): anyone reading the file for its purpose. Impact: the stated purpose makes no sense, and Purpose regions are the intent source in this repo. Fix: write 'consistent across the compiled assembly and restore graph checks'. In the same pass, correct the Design region of tests/timewarp-dev-tools-tests/standalone-host.browser.cs: it says SetupOnce builds and starts the host and then restores the fixture, but the shared host now restores the fixture first. Recurrence: none worth adding; this is a one-off edit slip.

### M4 — Severity: nit — Status: open

- Location: tests/timewarp-dev-tools-tests/diagrams-host.browser.cs:36

Opportunity. Using lines that only the deleted copies needed are still there. By text search, 'using System.Net;' has no remaining use in any of the ten *.browser.cs files; it served HttpStatusCode and IPAddress in the removed wait and port methods. 'using System.Collections.Immutable;', 'using Microsoft.CodeAnalysis;' and 'using Microsoft.CodeAnalysis.Text;' also look unused in diagram-catalog.build.cs, diagram-catalog.reread.cs, diagrams-plugin.render.cs, diagrams-sidebar.render.cs, diagrams-related-links.render.cs and diagrams-deep-links.render.cs, where the repository loaders were removed. Impact: leftover noise that suggests these files still do socket or Roslyn work. Fix: delete them and let the build confirm each one. Recurrence: IDE0005 would flag unused usings if the repo chose to enforce it; that is not part of this card.

## Reviewer notes

Reviewed the full test diff against master, the new test support files, the observed restore graphs, and the task card, goal restatement and recorded results. Nothing under source/ changes on this branch.

Shared setup (RR-tests-03): compared every migrated suite with its removed copy. Host project, fixture folder, environment values, scrollbar flag, 30 and 60 second waits, and page selectors match. The shared FileRepositoryLoader keeps PendingLoad, and FolderRepositoryLoader keeps the BeforeLoad and AfterEnumeration callbacks. AddProject callers pass the same metadata references as before. Generated mediator registration stays in each runfile. The one behavior that got worse is when the browser host picks its port (M1).

Dependency rules (RR-tests-05): checked the table against I1, I2, I4, I6 and I8 in the repository review and against the project files and project.assets.json. The exact project reference lists match the observed edges, and the host list limits its plugins to Repo Explorer. The three text tests and the second graph reader are removed as the card says, and both compiled-assembly checks remain. The test depends on restore output it does not produce (M2).

Leftovers (RR-tests-06): Hue is compared with a fixed number, the no-op Replace is gone, the wheel test polls data-scale above 1.1, which is the same threshold as before, and tests/.gitkeep is deleted.

The recorded results cover the change: 45 files and 263 cases, with the per-file counts adding up to that total, plus a clean build and audit. No full collection run is recorded. The branch merges with current master without text conflicts, and the changed master tests I read use only members the shared RoutedPage still provides; I did not build the merged tree. No targeted command was needed to check a suspected bug. The goal restatement matches the task.

Conclusion: sound change with no bugs found, and four small open findings to fix.
