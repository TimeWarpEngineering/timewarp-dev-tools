# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: c04d6feb80e901558d0789908b9256a9a5efa463..a02b8b19ae6c4c7eb2bd843a4fd93bc458f13d51
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 3 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/loading/repository-load-owner.cs:68

Violation. The first plugin's load waits in the slot with no freshness check until the second plugin opens, so the second plugin can be built from an old solution or an old failure. Trigger (produced): open the Repo Explorer overview, let an agent or editor add a model .cs file or a project, then open Diagrams for the first time. GetAsync calls Begin(replace: false) and receives the earlier load. DiagramCatalogBuilder takes its document and project paths from that solution, so the new file is not listed. The Diagrams watcher starts only at that point, after the edit, so no event arrives and the page shows Live with the diagram missing until Reload. The same happens with a failure: if the first load returned 'No .slnx file' or threw, PendingLazy keeps that result, and the second plugin's first open repeats it after the problem is fixed. Before this change each plugin's first open read the disk. Impact: this breaks the DiagramWorkspace Design rule that the watcher starts before the first read, and the card's warning that a cached load can go stale. Fix: never keep a load that returned a message or threw, and hand over a completed load only when nothing under the root changed since it started. For example, the owner can watch the root and retire the slot on a .cs, .csproj, .slnx, .props or .targets change, or it can share only loads still in flight. Update the DiagramWorkspace Design region to match. Recurrence: add tests to repository-load-owner.share.cs where a file is added between the map load and the first catalog load, and where the first load fails and the second plugin must load again.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/loading/repository-load-owner.cs:31

Violation. After both plugins have loaded once, every replacement leaves a whole Roslyn solution in memory that nobody can use. Begin(replace: false) is reached only from GetAsync while Current is null, which happens at most once per plugin for the life of the host. Reload, Open and the Diagrams watcher rebuild call Begin(replace: true), which creates a new Generation. Its single reader finishes, but Retired stays false, so DisposeIfIdle does nothing and the workspace is held until the next replacement or shutdown. Trigger (produced): open both pages, then press Reload in either one, or add a .csproj so Diagrams rebuilds. The new test shows it: in CatalogThenMap_Should_ShareOneLoadUntilOpenOrReload, 4 loads have finished and only 3 are disposed (lines 61-62), although both plugins already hold their results. Impact: before this change each workspace was disposed as soon as the map or catalog was built; now a large repository's solution stays resident for the rest of the session. Fix: have the owner track which plugins have made their first load, and hold the slot only while the other plugin has not. Otherwise retire the generation when its reader attaches, so it is disposed on release. Recurrence: assert Disposals equals Loads once both plugins have loaded and a Reload or Open has finished.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/loading/repository-load-owner.cs:73

Violation. A reader that joins a pending load gets no progress, because the shared load reports only to the first caller's IProgress and the second caller's argument is dropped. Diagrams loads through the overload that passes null. Trigger (produced): open /diagrams first, then switch to the Repo Explorer while that load is still running. RepositoryExplorer's LoadRun receives no loader reports, so its page shows 'Opening the solution...' through the whole design-time build and then jumps to mapping. Impact: the stage line is wrong for the longest part of the load, against the task 024 progress rule in the RepositoryExplorer Design region, and the stage timings are missing from the log. Before this change the Repo Explorer ran its own load and showed the right stage. Fix: have the Generation pass the loader its own IProgress that forwards to every attached reader and replays the latest report to a reader that joins late. Recurrence: add a test where the first reader passes null progress, the second joins while the load is gated, and the second must receive the DesignTimeBuild stage.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/057-load-a-solution-once-for-both-plugins-and-share-the-folder-browser/work.md:27

Opportunity. The recorded validation does not cover the existing behavior this change rewired. How to validate lists the build, the four new owner tests, one browser smoke and the audit. It records no run of ./bin/dev test or of the existing suites for the changed classes and pages, such as repository-explorer.open.cs, repository-explorer.progress.cs, diagram-catalog.reread.cs, diagrams-plugin.render.cs and the repo-explorer render tests. Trigger (produced): RepositoryExplorer and DiagramWorkspace now take their loader from the owner, and both pages render their folder listing through a new component. Impact: a reader of the record cannot tell whether the earlier open, progress, live-reload and folder-browser behavior still passes. Fix: after the fixes for M1 to M3, run ./bin/dev test and record the command and its result in work.md, naming any suite that was skipped and why.

## Evidence

- evidence/diagrams-page.png
- evidence/repo-explorer-page.png

## Reviewer summary

Round 1 review of task 057 at a02b8b1. The shared folder browser is a faithful extraction: same markup, selectors and styles, and each plugin keeps its own repository choice. The load owner's lease counting holds up for overlapping readers, retirement during a load, different roots and shutdown. Four findings are open.

M1: the second plugin to open can be served an old solution or an old failure. Diagrams can then miss files added since the Repo Explorer loaded, while its badge says Live.
M2: once both plugins have loaded, every Reload, Open or watcher rebuild leaves a full Roslyn solution in memory that no reader can ever use.
M3: the Repo Explorer loses its load progress when it joins a load Diagrams started.
M4: the recorded results do not cover the existing tests for the classes and pages this change rewired.

I ran no build, test, audit or targeted command; the findings come from reading the code, the new test's own assertions and the recorded results. I opened both screenshots and both pages read correctly. The implementer's goal restatement matches the task, so there is no misread to record. The branch is 12 commits behind master, and master has since changed DiagramsPage.razor (task 055), so expect to re-check that file when the branch is updated.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
