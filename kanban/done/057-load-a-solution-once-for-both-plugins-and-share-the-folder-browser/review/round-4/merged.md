# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 701a8f1c30863d4249104eb064a6185457437882..86363c2cba4629af3eb54ac4c260e78468b70c15
- Round: 4
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 6 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/loading/repository-load-owner.cs:92

Violation, fixed. A completed load, a message or an exception could be handed to the second plugin after the files had changed. Messages and exceptions retire the generation in LoadSharedAsync, and a kept solution is handed over only when RepositoryInputWatch.IsCurrent finds the same names, sizes and timestamps. The round 4 fix widens the set of files that check covers and changes nothing else on this path.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/loading/repository-load-owner.cs:208

Violation, fixed. A replacement load used to keep its Roslyn workspace in memory after its only reader finished. Begin(replace: true) retires the slot and returns the plain loader, so the reader owns and disposes its own workspace. The shared workspace is released when the slot is retired and its last lease ends. The owner file did not change in round 4.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/loading/repository-load-owner.cs:116

Violation, fixed. A reader that joined a pending load got no progress. The generation replays the latest report to a joining reader and forwards later ones under its own lock. JoiningMap_Should_ReceiveCurrentAndSubsequentBuildProgress covers it, and the path did not change in round 4.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/057-load-a-solution-once-for-both-plugins-and-share-the-folder-browser/work.md:53

Opportunity, fixed. The record lists passing runs of the open, progress, reread and render suites and the five suites round 2 found missing. The load owner entry now records 10 tests, which matches the test methods in the file. The full suite is left to CI.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/loading/repository-load-owner.cs:70

Violation, fixed. A direct visit to /diagrams loaded the same solution twice, because prerender finished before the circuit asked for the type map. A successful first load stays in the slot until the other plugin's first read consumes it, or until a change, a watcher error, Open or Reload retires it. Both sequential orders are tested for one load and one disposal.

### M6 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/loading/repository-load-owner.cs:79

Violation, fixed. A .cs or project file added while the first load was running could be missing from Diagrams while its badge said Live. The watch starts before the loader runs, and a joining reader compares the input files first, so it loads for itself when something changed. FileAddedDuringMap_Should_BeVisibleBeforeMapCompletes covers it.

### M7 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-repo-explorer/loading/repository-input-watch.cs:94

Violation, fixed. The Repo Explorer's first map could miss a Razor component added after Diagrams had loaded, because the input filter left out Razor files. IsInput now accepts .RAZOR and .CSHTML, and both the watcher and the handoff comparison use it. The Design region states that Razor files count because the map lists source-generated types. ComponentAddedAfterCatalog_Should_BeVisibleToFirstMapRead and ViewAddedAfterCatalog_Should_BeVisibleToFirstMapRead add one file of each type between two reads, and expect 2 loads with the new path visible to the second reader. The Results text in work.md now names these file types.

## Evidence

- evidence/diagrams-page.png
- evidence/repo-explorer-page.png

## Reviewer summary

Round 4 review of task 057 at 86363c2, covering fix commit 24efb2c. M7 is fixed, M1 to M6 stay fixed, and I found nothing new. No finding is open, so the disposition is clean.

The fix adds .razor and .cshtml to the one input filter that both the watcher and the handoff comparison use. A Razor component or view added between the two plugins' reads now forces a fresh load. The Design region says why these files count. Two new tests add one file of each type between reads and expect two loads, with the new file visible to the second reader. The existing .cs test keeps its assertions.

I read the diff, the full owner and watcher files, and the recorded results. The record lists 10 passing tests for repository-load-owner.share.cs, which matches the 10 test methods in the file. I did not run the build, the tests or the audit, and I ran no targeted test command this round.

I opened both screenshots. The Diagrams and Repo explorer titles match their content, and the shared folder browser shows the same listing, .slnx badges and Open buttons on both pages. The fix commit changed no UI files.

I added the review disposition under Results in work.md and left it unstaged for the host.

Still to watch: the full test suite is left to CI. The branch is 18 commits behind master. A read-only trial merge reported no conflicts, but master's task 055 also changed Diagrams behaviour, so CI on the merged result matters.
