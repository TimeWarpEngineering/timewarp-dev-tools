# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: a02b8b19ae6c4c7eb2bd843a4fd93bc458f13d51..3f5197d1c56dfc4efa908cd54b4c238fd2a33336
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-dev-tools-repo-explorer/loading/repository-load-owner.cs:156

Violation, fixed. A completed load, a message or an exception could be handed to the second plugin after the files had changed. LoadSharedAsync now retires the generation when the load ends, on success or failure, so a later reader loads again. FileAddedAfterMap_Should_BeVisibleToFirstCatalogRead and FailedRead_Should_RetryAfterMessageAndException cover both cases. The way it was fixed causes M5, and the case where a reader joins a running load is M6.

### M2 — Severity: bug — Status: fixed

- Location: source/timewarp-dev-tools-repo-explorer/loading/repository-load-owner.cs:186

Violation, fixed. A replacement load used to keep its Roslyn workspace in memory after its only reader finished. Every generation is now retired when its load completes, so the last lease disposes the workspace. CompletedReads_Should_ReleaseEveryLoadIncludingOpenAndReload asserts that Disposals equals Loads after each first read, Reload and Open. The fix for M5 must keep this for replacement loads.

### M3 — Severity: bug — Status: fixed

- Location: source/timewarp-dev-tools-repo-explorer/loading/repository-load-owner.cs:101

Violation, fixed. A reader that joined a pending load got no progress. The generation is now the loader's IProgress. It replays the latest report to a joining reader and forwards later ones, under a separate lock. I traced the lock order through LoadRun.Report and StartLocked and found no path that takes the progress lock while holding the explorer's lock. JoiningMap_Should_ReceiveCurrentAndSubsequentBuildProgress covers a first reader with null progress.

### M4 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/057-load-a-solution-once-for-both-plugins-and-share-the-folder-browser/work.md:42

Opportunity, fixed. The record now lists passing runs of the suites round 1 named: open, progress, reread, the Diagrams plugin render suite and every Repo Explorer render suite. It says the full suite is left to CI. diagram-catalog.build, diagrams-deep-links.render, diagrams-related-links.render, diagrams-sidebar.render and repository-explorer.recent also use the changed classes and have no recorded local run, so check them in CI.

### M5 — Severity: bug — Status: open

- Location: source/timewarp-dev-tools-repo-explorer/loading/repository-load-owner.cs:164

Violation. A direct visit to /diagrams still loads the same solution twice, which is the duplicate load this card names (diagrams-state.load-type-map.cs:32-39). Trigger (produced): start a host with both plugins and open /diagrams by URL. App.razor:25 renders Routes with InteractiveServer, so the page is prerendered. DiagramsPage.OnInitializedAsync awaits LoadRepository, which awaits the whole catalog load, before the HTML is sent. LoadTypeMap runs only in the interactive OnAfterRenderAsync (DiagramsPage.razor:80), after that load has completed. LoadSharedAsync has retired the generation by then, so RepositoryExplorer.GetAsync starts a second MSBuildWorkspace load. The other direction is the same: a type pane opened after the Repo Explorer has loaded starts a full Diagrams load through DiagramsRelatedLinkContributor. Impact: the design-time build runs twice, and only overlapping reads are shared. The task goal is one load for both plugins, and the source review asked for a test that counts loads when both plugins open the same root. repository-load-owner.share.cs:50-53 now expects 2 loads for catalog then map, where round 1's version expected 1. Round 1 of this review suggested in-flight-only sharing, and that advice was wrong. Fix: keep a successful first load for the other plugin's first read, and make it safe to keep. The owner starts a watcher on the root before the loader runs and retires the slot on a .cs, .csproj, .slnx, .props or .targets change or a folder change outside bin, obj and dot folders, and on a watcher error or a watcher that cannot start. A message, an exception, Open and Reload also retire it. The second plugin's first read consumes the slot, and replacement loads are released when their reader finishes, so M1 and M2 stay fixed. Update the Purpose and Design regions of the owner and of DiagramWorkspace. Recurrence: restore the test that awaits the catalog and then the map on an unchanged root and expects 1 load and 1 disposal, add the same test in the other order, and keep the added-file and failed-load tests.

### M6 — Severity: bug — Status: open

- Location: source/timewarp-dev-tools-diagrams/catalog/diagram-workspace.cs:10

Violation. A file added while the first load is running can be missing from Diagrams while its badge says Live. Trigger (produced): open the Repo Explorer on a large repository, let an agent add a model .cs file or a project after MSBuild has evaluated the projects, then open Diagrams before that load ends. The RepositoryExplorer Design region says the design-time build can take most of a minute. Diagrams starts its watcher only when its own BuildAsync runs, after the edit, and then joins the running load. DiagramCatalogBuilder takes its document and project paths from that solution, so the new file is not listed and no event arrives. Edits to files already in the solution are safe, because the builder reads their text from disk. Impact: the diagram is missing until Reload or the next save of that file. Before this change the watcher always started before Diagrams' own read, so the edit was not lost. Fix: the owner's watcher from M5 also covers this. When a relevant change arrives during the load, retire the generation, so a reader that comes later loads for itself; LoadAsync already does that for a retired generation. Recurrence: a test that gates the first load, adds a file under the root, then starts the second read and expects 2 loads with the file visible to the second reader.

## Reviewer notes

I reviewed the fix commit a092523 against M1 to M4, the task goal and the original RR-diagrams-08 disposition, then followed the owner into RepositoryExplorer, DiagramWorkspace, DiagramCatalogBuilder, DiagramsPage and the related-link contributor. Lease counting, retirement during a load, failure release, progress ordering and lock order hold up by reading, and the new tests exercise the four earlier findings. The main problem is how M1 was fixed: retiring every load on completion means the two plugins share only when their reads overlap, and the prerendered /diagrams page never overlaps with its own type map request (M5). A smaller stale-read window remains when a reader joins a running load (M6). The implementer's restated M1 goal conflicts with the task's one-load goal, so I recorded it under Learnings in work.md. The recorded validation covers the suites round 1 named. I ran no gates and no targeted command. In the screenshots, the Diagrams page shows its title with the repository path, the folder listing under the path box, three .slnx badges with Open buttons, and the diagram below. The Repo Explorer shows the same listing inside the Change repository popover under Recent. Title, placement and copy fit the content on both pages, and the fix commit changed no UI files.
