# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 2c536586909244124a0d4a3e7b17168437eb31f1..8980329d78d01bf0e1de66017f8cf94820c4f3d9
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 2 | 0 | 1 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-workspace.cs:441

Violation. Renaming a folder that is, or contains, a project folder removes its models and never adds them back, while the page still says Live. Trigger (produced): rename source/foo, which holds foo.csproj, to source/bar and update the .slnx, or switch to a branch that did so. Git history shows many such project folder moves, for example 6 in timewarp-amuru, 6 in timewarp-jaribu and 105 in timewarp-state. Reread drops the entries under the old folder, because the old path still matches the old project path. ModelFiles then finds nothing under the new folder, because IsLiveModelFile (diagram-catalog-builder.cs:144) tests DiagramCatalog.ProjectPaths from the last full load. The .slnx edit does not help: RereadSolution (diagram-catalog-builder.cs:131) reuses the same old ProjectPaths. Impact: the models disappear with no warning until someone presses Reload, so RR-diagrams-01 (read the model files under the new folder) is not met for these folders. The same old list also hides models in a project newly added to the solution, which live reload showed before this change. Fix: when the set of projects may have changed (a .slnx change, a .csproj created, deleted or renamed, or a queued folder that held or now holds a project), run a full reload through the same Start path the overflow case uses, so ProjectPaths is rebuilt. Recurrence: a workspace test that renames a project folder, updates the .slnx, and expects each model once under the new path.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-workspace.cs:235

Opportunity. The recursive watcher now starts before anything checks that the folder has a .slnx. Before this change it started only after a catalog had loaded. Trigger (produced): the page enables 'Open this folder' on any folder, so a user can open their home folder or a folder of repositories. Impact: instead of the immediate 'No .slnx file' message, the host first adds a watch for every subfolder and then throws them all away. It does this while holding GateLock, so every other tab that reads the workspace waits too. Evidence: one targeted command, a throwaway program that set EnableRaisingEvents on a recursive FileSystemWatcher for /home/steve, returned after 5398 ms. Fix: in BuildAsync, call StartWatching only when the root folder holds a .slnx (SolutionRepositoryLoader.SolutionPattern, top folder only). The loader still produces the message. Recurrence: a workspace test that opens a folder without a .slnx and checks that no watcher was started during the load.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/timewarp-dev-tools-tests/diagram-catalog.reread.cs:273

Opportunity. No test checks the Live label on the page after a watcher failure. RR-diagrams-02 is about that label, and the review disposition in task 036 asks for tests of both the workspace result and the indicator on the page. The new tests check only the workspace result. The one render test that expects no Live label (diagrams-sidebar.render.cs:78) covers a failed Open, not a watcher failure. The rename test also never edits a file after the rename, which is the second half of RR-diagrams-01 (the edit is what listed the model twice) and the recurrence test named there. Trigger: a later change to RefreshCatalogActionSet or DiagramsPage.razor:259 can bring back a false Live label with all tests passing. Fix: add a render test that raises a watcher error and expects diagrams-live to be gone and diagrams-live-message to show the reason. In the rename test, edit the moved file and expect the model still listed once. Recurrence: these two tests.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-workspace.cs:12

Opportunity. The Design regions and the plugin readme do not describe the new behavior. The diagram-workspace.cs Design region does not mention folder events, the warning published when a running watcher fails, or the full reload after an overflow. The diagram-catalog-builder.cs Design region (lines 12-22) does not state the rule that a live file must sit under a project folder. source/timewarp-dev-tools-diagrams/readme.md:97-105 still says any changed .cs file in the repository is re-read, and names only a watcher that could not start as a reason to press Reload. Impact: the next editor cannot see why Reread ignores a file, and a user cannot tell why a file outside a project does not appear. Fix: add one sentence per behavior to each Design region and update the readme section, including whatever M1 changes about new and moved projects. Recurrence: none that code can enforce.

### M5 — Severity: suggestion — Status: wontfix

- Axis: general
- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-catalog-builder.cs:144

Opportunity. A full load reads every document in the solution, including files a project links from outside its own folder, but live reload now ignores edits to those files. Trigger: a model in a linked file outside every project folder. timewarp-ganda has that layout: its solution lists source/timewarp-ganda/editions/ganda/ganda.csproj, and editions/Directory.Build.props:72-76 links ../endpoints, ../services and ../behaviors. Impact: such a model would load once and then stay old under a Live label. A search for Machine.Named, ClassModel.Named and similar calls found no model in those ganda folders. The linked ramani example models all sit under another project in the same solution. Possible fix: keep the loaded document paths in the catalog and accept those paths as well as files under a project folder. Recurrence: a test with a linked model file. Wontfix rationale: the card sets the project-folder rule explicitly, and no org model is affected today. Reopen it as its own task if a model is added to a linked folder.

## Reviewer summary

Round 1 review of task 054 at 8980329. A fix pass is needed: one bug, two suggestions and one nit are open, and one suggestion is accepted as wontfix.

What works, from reading the code: a renamed folder inside a project replaces its models. Sibling folders outside a project are ignored. Edits made during the first read are queued. A watcher failure publishes a catalog with a higher version, and an overflow starts a full reload. The implementer's restatement matches the card, so there is no misread.

Main problem (M1): when the renamed folder is a project folder, or contains one, its old models are removed and the new ones never appear, while the page still says Live. The new project-folder filter uses the project list from the last full load, and nothing refreshes that list. Project folder renames are common in the org's repos.

Gates: I did not run the build, the tests or the audit. The recorded results show a clean build, seven passing tests in diagram-catalog.reread.cs and a clean audit. They do not show a full test run, so CI has to cover that.

Targeted checks: I ran small throwaway programs in /tmp, since removed, for two suspected bugs. Starting a recursive watcher on /home/steve took 5.4 seconds, which supports M2. Disposing a watcher from its own startup error, with the lock held, did not deadlock or throw, so there is no finding there.

I added the round 1 disposition to work.md. No product files were changed.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
