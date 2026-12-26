# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 3f5197d1c56dfc4efa908cd54b4c238fd2a33336..701a8f1c30863d4249104eb064a6185457437882
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 5 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/loading/repository-load-owner.cs:92

Violation, fixed. A completed load, a message or an exception could be handed to the second plugin after the files had changed. Messages and exceptions now retire the generation in LoadSharedAsync. A kept solution is handed over only when RepositoryInputWatch.IsCurrent finds the same names, sizes and timestamps. FileAddedAfterMap_Should_BeVisibleToFirstCatalogRead and FailedRead_Should_RetryAfterMessageAndException cover this. The file types the check leaves out are M7.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/loading/repository-load-owner.cs:208

Violation, fixed. A replacement load used to keep its Roslyn workspace in memory after its only reader finished. Begin(replace: true) now retires the slot and returns the plain loader, so the reader owns and disposes its own workspace. The shared workspace is released when the slot is retired and its last lease ends. ReadBothAsync asserts that Disposals equals Loads after the shared read, Reload and Open.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/loading/repository-load-owner.cs:116

Violation, fixed. A reader that joined a pending load got no progress. The generation replays the latest report to a joining reader and forwards later ones under its own lock. The round 3 fix did not change this path, and JoiningMap_Should_ReceiveCurrentAndSubsequentBuildProgress still covers it.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/057-load-a-solution-once-for-both-plugins-and-share-the-folder-browser/work.md:58

Opportunity, fixed. The record lists passing runs of every suite round 1 named. It now also lists the five suites round 2 found missing: diagram-catalog.build, diagrams-deep-links.render, diagrams-related-links.render, diagrams-sidebar.render and repository-explorer.recent. The full suite is left to CI.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/loading/repository-load-owner.cs:70

Violation, fixed. A direct visit to /diagrams loaded the same solution twice, because prerender finished before the circuit asked for the type map. A successful first load now stays in the slot until the other plugin's first read consumes it, or until a change, a watcher error, Open or Reload retires it. CatalogThenMap_Should_ShareOnceAndReleaseReplacements and MapThenCatalog_Should_ShareOnceAndReleaseReplacements expect 1 load and 1 disposal for the two sequential reads.

### M6 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/loading/repository-load-owner.cs:79

Violation, fixed. A .cs or project file added while the first load was running could be missing from Diagrams while its badge said Live. The owner's watch starts before the loader runs, and a joining reader compares the input files first, so it loads for itself when something changed. FileAddedDuringMap_Should_BeVisibleBeforeMapCompletes gates the first load, adds a file, and expects 2 loads with the file visible to the second reader.

### M7 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/loading/repository-input-watch.cs:93

Violation. The Repo Explorer's first map can miss a Razor component that already exists on disk. IsInput accepts only .cs, .csproj, .slnx, .props and .targets, so adding, renaming or deleting a .razor file neither retires the kept load nor fails IsCurrent. RepositoryMapBuilder lists source-generated types (repository-map-builder.cs:233), and the Razor generator makes one type per .razor file. Trigger (produced): open Diagrams, let an agent or editor add a component to an existing folder without touching a .cs or project file, then open Repo Explorer for the first time. This repository has 38 .razor files under source/. Impact: the new component is missing from the map until Reload. Before this change the Repo Explorer's first open read the disk. The Results line in work.md that says an edit forces a fresh read is also not true for these files. Checked with one targeted command, a temporary runfile outside the repository, because the recorded tests use an empty in-memory solution and cannot show this. It loaded a one-project Razor library through RepositoryLoadOwner, added Second.razor, waited a second and loaded again. The owner returned the same solution and the map lacked Second, while a fresh SolutionRepositoryLoader load listed it. Round 2 of this review gave the same extension list in its M5 fix text, so the omission came from that advice. Fix: add .RAZOR and .CSHTML to IsInput, which covers both the watcher and the handoff comparison, and say in the Design region that Razor files count because the map lists generated types. Recurrence: extend the added-file tests in repository-load-owner.share.cs with an added .razor file and expect 2 loads.

## Evidence

- evidence/diagrams-page.png
- evidence/repo-explorer-page.png

## Reviewer summary

Round 3 review of task 057 at 701a8f1, covering fix commit 47ede51. M5 and M6 are fixed, and M1 to M4 stay fixed. One new bug, M7, is open, so this needs one more small fix pass.

The owner now starts watching the root before the first load. It keeps a successful load for the other plugin's first read, and it compares file names, sizes and timestamps before handing that load over. The tests now expect one load and one disposal in both orders. They also cover a file added during a load and after it.

M7: the new watch looks at .cs, .csproj, .slnx, .props and .targets files, but not .razor. The Repo Explorer lists Razor components because it maps source-generated types. If someone opens Diagrams, a component is added, and Repo Explorer is then opened for the first time, the new component is missing until Reload. My round 2 fix text gave that same extension list, so the omission started with this review. The fix is to add .razor and .cshtml to the list, plus a test.

I ran one targeted command to check M7: a temporary script outside the repository that used the real loader and owner on a one-project Razor library. After Second.razor was added, the owner handed back the old solution and the map lacked Second. A fresh load listed it. I removed the script and its folder. I did not run the build, the test suite or the audit.

I opened both screenshots and both pages read correctly. The fix commit changed no UI files.

Still to watch: the full test suite is left to CI. The branch is 17 commits behind master, and master's task 055 also changed DiagramsPage.razor, so re-check that file when the branch is updated. work.md still needs the final review disposition under Results once no finding is open.

## Reviewer detail

fix pass needed for open findings M7
