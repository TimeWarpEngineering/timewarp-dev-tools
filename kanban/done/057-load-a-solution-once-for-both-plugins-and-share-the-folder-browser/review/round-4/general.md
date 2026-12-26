# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 701a8f1c30863d4249104eb064a6185457437882..86363c2cba4629af3eb54ac4c260e78468b70c15
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-dev-tools-repo-explorer/loading/repository-load-owner.cs:92

Violation, fixed. A completed load, a message or an exception could be handed to the second plugin after the files had changed. Messages and exceptions retire the generation in LoadSharedAsync, and a kept solution is handed over only when RepositoryInputWatch.IsCurrent finds the same names, sizes and timestamps. The round 4 fix widens the set of files that check covers and changes nothing else on this path.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-dev-tools-repo-explorer/loading/repository-load-owner.cs:208

Violation, fixed. A replacement load used to keep its Roslyn workspace in memory after its only reader finished. Begin(replace: true) retires the slot and returns the plain loader, so the reader owns and disposes its own workspace. The shared workspace is released when the slot is retired and its last lease ends. The owner file did not change in round 4.

### M3 — Severity: bug — Status: fixed

- Location: source/timewarp-dev-tools-repo-explorer/loading/repository-load-owner.cs:116

Violation, fixed. A reader that joined a pending load got no progress. The generation replays the latest report to a joining reader and forwards later ones under its own lock. JoiningMap_Should_ReceiveCurrentAndSubsequentBuildProgress covers it, and the path did not change in round 4.

### M4 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/057-load-a-solution-once-for-both-plugins-and-share-the-folder-browser/work.md:53

Opportunity, fixed. The record lists passing runs of the open, progress, reread and render suites and the five suites round 2 found missing. The load owner entry now records 10 tests, which matches the test methods in the file. The full suite is left to CI.

### M5 — Severity: bug — Status: fixed

- Location: source/timewarp-dev-tools-repo-explorer/loading/repository-load-owner.cs:70

Violation, fixed. A direct visit to /diagrams loaded the same solution twice, because prerender finished before the circuit asked for the type map. A successful first load stays in the slot until the other plugin's first read consumes it, or until a change, a watcher error, Open or Reload retires it. Both sequential orders are tested for one load and one disposal.

### M6 — Severity: bug — Status: fixed

- Location: source/timewarp-dev-tools-repo-explorer/loading/repository-load-owner.cs:79

Violation, fixed. A .cs or project file added while the first load was running could be missing from Diagrams while its badge said Live. The watch starts before the loader runs, and a joining reader compares the input files first, so it loads for itself when something changed. FileAddedDuringMap_Should_BeVisibleBeforeMapCompletes covers it.

### M7 — Severity: bug — Status: fixed

- Location: source/timewarp-dev-tools-repo-explorer/loading/repository-input-watch.cs:94

Violation, fixed. The Repo Explorer's first map could miss a Razor component added after Diagrams had loaded, because the input filter left out Razor files. IsInput now accepts .RAZOR and .CSHTML, and both the watcher and the handoff comparison use it. The Design region states that Razor files count because the map lists source-generated types. ComponentAddedAfterCatalog_Should_BeVisibleToFirstMapRead and ViewAddedAfterCatalog_Should_BeVisibleToFirstMapRead add one file of each type between two reads, and expect 2 loads with the new path visible to the second reader. The Results text in work.md now names these file types.

## Reviewer notes

Reviewed the delta 701a8f1..86363c2. Its only product change is the input filter and one Design line in repository-input-watch.cs. The test change is in repository-load-owner.share.cs, and the rest is kitchen files.

Correctness: IsInput is the single filter behind both Relevant (watcher events) and EnumerateInputs (the handoff snapshot), so the one-line change closes M7 on both paths. The extension is upper-cased before matching, so case does not matter. Hidden, bin and obj folders are still skipped, so build output does not retire a load.

Tests: the existing added-file test became a shared helper with the same assertions, and the fake loader now lists Added.* instead of only Added.cs. The .cs case is not weakened. The two new cases would fail without the filter change, because the second read would reuse the first load.

Goal check: the implementation matches the card. One owner manages the workspace lifetime and drops it on Open or Reload, one load serves both plugins, the folder browser is shared, and each plugin keeps its own repository choice. The M7 restatement matches the finding, so there is no new misread to record.

Record: the validation list covers the change, and its count of 10 tests matches the file.

Screenshots: both pages have the right title for their content. The folder browser sits inline under the repository box on Diagrams and inside the Change repository panel on Repo explorer, with matching badges and buttons.

Conclusion: M7 is fixed, no new findings, nothing open.
