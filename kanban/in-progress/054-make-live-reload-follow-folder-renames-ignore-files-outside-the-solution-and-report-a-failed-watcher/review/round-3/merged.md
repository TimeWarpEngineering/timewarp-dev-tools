# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 77e3fea8d639012f9d3e7565b67ded8e93b966b7..5bdd6c48c9672c04bab055bd70ad149bd236bdb5
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 2 | 1 |
| nit | 0 | 2 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-workspace.cs:450

Violation, fixed in round 2. Renaming a folder that is or contains a project folder removed its models and never added them back, because the project list came from the last full load. A .slnx change, a created, deleted or renamed .csproj, and a queued folder that holds a project now start a full reload that rebuilds ProjectPaths. The round 3 changes leave this path intact.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-workspace.cs:228

Opportunity, fixed in round 2. The recursive watcher started before anything checked for a .slnx. BuildAsync still starts it only when the root folder itself holds a .slnx, and MissingSolution_Should_SkipWatchingDuringLoad covers it.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/timewarp-dev-tools-tests/diagrams-sidebar.render.cs:64

Opportunity, fixed in round 2. No test checked the Live label after a watcher failure, and the rename test never edited the moved file. WatcherFailure_Should_ReplaceLiveWithTheReason and the extended folder rename test cover both.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/readme.md:97

Opportunity, fixed in round 2. The Design regions and the readme's Live reload section describe folder events, the project-folder rule, the reload on project changes, the watcher warning and the reload after an overflow. The Design region of diagram-workspace.cs was shortened in this round and still states those rules.

### M5 — Severity: suggestion — Status: wontfix

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:144

Opportunity. A full load reads every document in the solution, including files a project links from outside its own folder, but live reload ignores edits to those files. Trigger: a model in a linked file outside every project folder; timewarp-ganda has that layout. Impact: such a model would load once and then stay old under a Live label. Possible fix: keep the loaded document paths in the catalog and accept those as well. Recurrence: a test with a linked model file. Wontfix rationale, unchanged from round 1: the card sets the project-folder rule explicitly, and round 1 found no org model affected. Reopen it as its own task if a model is added to a linked folder.

### M6 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-workspace.cs:406

Violation, fixed. A .slnx that could not be read during an automatic reload turned live reload off until someone pressed Reload. LoadAsync no longer stops the watcher when a load fails, and it restarts the debounce timer for edits queued during that load. Reread now starts a new load when there is no catalog and a solution or project edit is queued. WithWarning handles a result with no catalog, so a watcher error after a failed load no longer dereferences null. A retry needs a new file event, so a broken file does not cause a loop. BrokenSolution_Should_ReloadAutomaticallyAfterRepair breaks the .slnx, repairs it, and expects a newer catalog and a running watcher without calling ReloadAsync. The page message now says 'Diagrams could not load' instead of blaming another tab, and the render test checks that text.

### M7 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/features/diagrams/diagrams-state.reload-repository.cs:6

Opportunity, fixed. The Design region said Reload was for a project added to the solution. It now says live reload follows new files, folder moves and project changes, that a solution or project edit retries a failed load, and that Reload restarts a watcher that stopped or could not start. This matches the code.

### M8 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/components/pages/DiagramsPage.razor:271

Opportunity. The out-of-date banner names the repository that could not load but not why, although the failed result carries the reason in Message. Trigger (produced): conflict markers in the .slnx while a page is open, as in evidence/diagrams-page.png. Impact: the reader learns that the load failed but not that the solution file is the cause, until they press Reload or open a new tab, where the message is shown. Possible fix: add failedDiagramCatalogResult.Message to the banner, and say that repairing the solution also retries the load. Recurrence: a render assertion that the banner contains the loader's message. Wontfix rationale: the banner is older than this task, this change only corrected its wording, the text is accurate, and the card says to change only what it names.

## Evidence

- diagrams-page.png

## Reviewer summary

Round 3 review of task 054 at 5bdd6c4, covering the changes since 77e3fea. No findings are open, so the task can move on. The disposition is accepted-exceptions, because M5 and M8 are accepted as wontfix.

M6 is fixed. When the solution file cannot be read, the watcher now keeps running and holds any queued edits. The next solution or project edit starts a new load. A new test breaks the .slnx, repairs it, and expects a new catalog without anyone pressing Reload. M7 is fixed: the Design note on Reload now matches the behavior.

I added one nit, M8, as wontfix. The out-of-date banner names the repository but does not say why the load failed. The banner is older than this task and the card does not name it.

One limit remains. If a reload runs while the root has no .slnx at all, no watcher starts, so restoring the file needs a manual Reload. That follows from the M2 fix, and the readme says watching requires a .slnx.

The implementer's restatement matches the card, so there is no misread to record. I viewed the screenshot diagrams-page.png. It shows the warning and no Live label, as intended.

Gates: I did not run the build, the tests or the audit, and I ran no targeted command. The recorded results show a clean build, ten passing tests in diagram-catalog.reread.cs, seven in diagrams-sidebar.render.cs, and an audit with no failures. They do not show a full test run, so CI has to cover that. The branch is 17 commits behind master. In the Diagrams source and the test folder, master's newer commits are Repo Explorer keyboard focus and jump fixes.

I added the round 3 disposition to work.md and left it unstaged. No product files were changed.
