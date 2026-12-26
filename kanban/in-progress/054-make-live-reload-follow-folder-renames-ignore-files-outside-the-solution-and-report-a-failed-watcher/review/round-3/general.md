# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 77e3fea8d639012f9d3e7565b67ded8e93b966b7..5bdd6c48c9672c04bab055bd70ad149bd236bdb5
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-workspace.cs:450

Violation, fixed in round 2. Renaming a folder that is or contains a project folder removed its models and never added them back, because the project list came from the last full load. A .slnx change, a created, deleted or renamed .csproj, and a queued folder that holds a project now start a full reload that rebuilds ProjectPaths. The round 3 changes leave this path intact.

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-workspace.cs:228

Opportunity, fixed in round 2. The recursive watcher started before anything checked for a .slnx. BuildAsync still starts it only when the root folder itself holds a .slnx, and MissingSolution_Should_SkipWatchingDuringLoad covers it.

### M3 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-dev-tools-tests/diagrams-sidebar.render.cs:64

Opportunity, fixed in round 2. No test checked the Live label after a watcher failure, and the rename test never edited the moved file. WatcherFailure_Should_ReplaceLiveWithTheReason and the extended folder rename test cover both.

### M4 — Severity: nit — Status: fixed

- Location: source/timewarp-dev-tools-diagrams/readme.md:97

Opportunity, fixed in round 2. The Design regions and the readme's Live reload section describe folder events, the project-folder rule, the reload on project changes, the watcher warning and the reload after an overflow. The Design region of diagram-workspace.cs was shortened in this round and still states those rules.

### M5 — Severity: suggestion — Status: wontfix

- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:144

Opportunity. A full load reads every document in the solution, including files a project links from outside its own folder, but live reload ignores edits to those files. Trigger: a model in a linked file outside every project folder; timewarp-ganda has that layout. Impact: such a model would load once and then stay old under a Live label. Possible fix: keep the loaded document paths in the catalog and accept those as well. Recurrence: a test with a linked model file. Wontfix rationale, unchanged from round 1: the card sets the project-folder rule explicitly, and round 1 found no org model affected. Reopen it as its own task if a model is added to a linked folder.

### M6 — Severity: bug — Status: fixed

- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-workspace.cs:406

Violation, fixed. A .slnx that could not be read during an automatic reload turned live reload off until someone pressed Reload. LoadAsync no longer stops the watcher when a load fails, and it restarts the debounce timer for edits queued during that load. Reread now starts a new load when there is no catalog and a solution or project edit is queued. WithWarning handles a result with no catalog, so a watcher error after a failed load no longer dereferences null. A retry needs a new file event, so a broken file does not cause a loop. BrokenSolution_Should_ReloadAutomaticallyAfterRepair breaks the .slnx, repairs it, and expects a newer catalog and a running watcher without calling ReloadAsync. The page message now says 'Diagrams could not load' instead of blaming another tab, and the render test checks that text.

### M7 — Severity: nit — Status: fixed

- Location: source/timewarp-dev-tools-diagrams/features/diagrams/diagrams-state.reload-repository.cs:6

Opportunity, fixed. The Design region said Reload was for a project added to the solution. It now says live reload follows new files, folder moves and project changes, that a solution or project edit retries a failed load, and that Reload restarts a watcher that stopped or could not start. This matches the code.

### M8 — Severity: nit — Status: wontfix

- Location: source/timewarp-dev-tools-diagrams/components/pages/DiagramsPage.razor:271

Opportunity. The out-of-date banner names the repository that could not load but not why, although the failed result carries the reason in Message. Trigger (produced): conflict markers in the .slnx while a page is open, as in evidence/diagrams-page.png. Impact: the reader learns that the load failed but not that the solution file is the cause, until they press Reload or open a new tab, where the message is shown. Possible fix: add failedDiagramCatalogResult.Message to the banner, and say that repairing the solution also retries the load. Recurrence: a render assertion that the banner contains the loader's message. Wontfix rationale: the banner is older than this task, this change only corrected its wording, the text is accurate, and the card says to change only what it names.

## Reviewer notes

Reviewed the changes from 77e3fea to 5bdd6c4: the failed-load path in diagram-workspace.cs, the banner text in DiagramsPage.razor, the Reload design note, the two test changes, the recorded results and the screenshot. I also read the page's refresh and adopt actions to follow a failed load and its repair through to an open tab.

Failed loads: the watcher starts before the read and survives a load that throws. Edits queued during that load restart the timer once the failed result is stored. A later solution or project edit starts a new load, and the page clears its warning when it adopts the newer result. Each load has a new generation number, so callbacks from the old watcher are dropped. A retry happens only after a new file event, so a file that stays broken does not loop. An overflow after a failed load also starts a reload.

Remaining limit, not raised as a finding: if a reload runs while the root has no .slnx, no watcher starts, so restoring the file needs a manual Reload. This follows from the M2 fix, and the readme says watching requires a .slnx.

Screenshot: the Diagrams title matches the content, the warning sits directly under the header, and Live is absent. The banner names the repository but not the cause, which is M8. The empty list is expected, because the recorded check used a temporary host with no domain readers.

Record: the results name a clean build, both focused test files, the audit and a browser check of the break and repair. That covers this change. No full test run is recorded, so CI has to cover it.

Conclusion: M6 and M7 are fixed, M5 and M8 are accepted as wontfix, and nothing is open.
