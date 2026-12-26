# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 8980329d78d01bf0e1de66017f8cf94820c4f3d9..77e3fea8d639012f9d3e7565b67ded8e93b966b7
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-workspace.cs:450

Violation, fixed. Renaming a folder that is or contains a project folder removed its models and never added them back, because the project list came from the last full load. Now a .slnx change, a .csproj that is created, deleted or renamed, and a queued folder that held or now holds a project all start a full reload through Start, which rebuilds ProjectPaths. A folder renamed before its .slnx is updated also recovers: the first reload logs the missing project and keeps watching, and the .slnx edit starts another. ProjectRename_Should_RebuildProjectPathsAndMoveModelsOnce covers the move. The failed-load side effect of this fix is M6.

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-workspace.cs:236

Opportunity, fixed. The recursive watcher started before anything checked for a .slnx, so opening a large folder without one was slow and held GateLock. BuildAsync now starts the watcher only when the root folder itself holds a .slnx. MissingSolution_Should_SkipWatchingDuringLoad checks that no watcher runs during such a load.

### M3 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-dev-tools-tests/diagrams-sidebar.render.cs:64

Opportunity, fixed. No test checked the Live label after a watcher failure, and the rename test never edited the moved file. WatcherFailure_Should_ReplaceLiveWithTheReason now raises a watcher error on the rendered page and expects Live to be gone and the reason shown. The folder rename test now edits the moved file and expects the model listed once.

### M4 — Severity: nit — Status: fixed

- Location: source/timewarp-dev-tools-diagrams/readme.md:97

Opportunity, fixed. The Design regions of diagram-workspace.cs and diagram-catalog-builder.cs and the readme's Live reload section now describe folder events, the project-folder rule, the reload on project changes, the warning after a watcher failure and the reload after an overflow. One related Design note in another file was missed; it is M7.

### M5 — Severity: suggestion — Status: wontfix

- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:144

Opportunity. A full load reads every document in the solution, including files a project links from outside its own folder, but live reload ignores edits to those files. Trigger: a model in a linked file outside every project folder; timewarp-ganda has that layout. Impact: such a model would load once and then stay old under a Live label. Possible fix: keep the loaded document paths in the catalog and accept those as well. Recurrence: a test with a linked model file. Wontfix rationale, unchanged from round 1: the card sets the project-folder rule explicitly, and round 1 found no org model affected. Reopen it as its own task if a model is added to a linked folder.

### M6 — Severity: bug — Status: open

- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-workspace.cs:188

Violation. A .slnx that cannot be read when the automatic reload runs turns live reload off for good. Trigger (produced): a merge or rebase leaves conflict markers in the .slnx, or someone saves it half edited. Org repos do merge competing .slnx edits, for example timewarp-ganda merges 2bd120493, 1566649ca and 52d129984. The path: QueuePath (line 382) marks the .slnx edit as a reload, Reread calls Start (line 456), the load throws, BuildAsync returns a result with no catalog, and LoadAsync calls StopWatching (line 190). StopWatching also clears any repair that was queued during the load. Impact: after the file is repaired nothing reloads until someone presses Reload. An open tab keeps its old diagrams under 'Another tab could not load', which names the wrong cause, and a newly opened page shows only the error. Before this change a .slnx edit only redrew the solution diagrams and the watcher kept running. Evidence: one targeted command, a throwaway program that opened a copy of the sample solution with MSBuildWorkspace 5.13.0, threw XmlException once a conflict marker was added. Fix: when a load fails but the watcher started, keep the watcher and its queued events, and let Reread start a new load when there is no catalog and a solution or project change is queued (today it returns early at line 423). Also reword the page message so it does not blame another tab for an automatic reload. Recurrence: a workspace test whose loader throws while the .slnx is broken, then repairs the file and expects a new catalog without calling ReloadAsync.

### M7 — Severity: nit — Status: open

- Location: source/timewarp-dev-tools-diagrams/features/diagrams/diagrams-state.reload-repository.cs:6

Opportunity. The Design region still says 'Live reload covers edits to existing files; Reload is for a project added to the solution or a watcher that could not start.' Trigger: anyone reading this file after the change. Impact: it contradicts the new behavior, where live reload picks up new files and folder moves, and adding a project reloads automatically. Fix: say that Reload is for a watcher that could not start or has stopped, and match whatever M6 changes about failed loads. Recurrence: none that code can enforce.

## Reviewer notes

Reviewed the product and test changes from 8980329 to 77e3fea: diagram-workspace.cs, the new diagram-folder-scan.cs, the Design region of diagram-catalog-builder.cs, the readme, and the reread and render tests. Also read the code they reach: the solution loader, the refresh, load and reload actions, the Diagrams page, and where the related-link contributor listens for catalog changes. The implementer's restatement still matches the card, so there is no misread to record. M1 to M4 are fixed, by reading the code and the recorded results. The lock order and generation checks around the new reload hold: a reload starts only if its snapshot is still current, and events that arrive while the solution loads are queued and handled afterwards. A missing project only logs a diagnostic, so the time between renaming a folder and updating the .slnx is safe. The new reload path has one real gap: when the load fails, the watcher is turned off, so a .slnx that is briefly unreadable ends live reload until someone presses Reload (M6). One Design note on the Reload action is out of date (M7). The recorded results cover the build, both focused test files and the audit, but no full test run. Conclusion: a fix pass is needed, mainly for M6.
