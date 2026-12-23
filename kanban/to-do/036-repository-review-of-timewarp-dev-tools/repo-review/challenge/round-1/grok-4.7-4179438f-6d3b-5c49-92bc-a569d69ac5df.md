# Challenge round 1

- Challenger: grok-4.7 / 4179438f-6d3b-5c49-92bc-a569d69ac5df
- Date: 2026-12-23
- Independence: `different model` for every finding. claude-opus-5-6 raised them all. This session revised none of them before this round.
- Scope: the 76 open findings. Merged rows RR-explorer-ui-05 and RR-explorer-ui-09 are covered through RR-diagrams-03 and RR-diagrams-09.
- Misses: none. Examined areas did not yield a new correctness bug outside these IDs.

Group A was tested in RR-diagrams-03 and RR-x-01. A failed load must not replace what an idle tab shows. One shared type is justified for a plugin's choice, its load, and one completion event. It is not justified for forcing Repo Explorer and Diagrams onto one repository.

## RR-shell-01

- Independence: different model
- Verdict: Uphold
- Why: `DevToolsPage.razor:4` is `/{PluginId}/{*SubPath:nonfile}`. `DevToolsPluginContext.Link` (`dev-tools-plugin-context.cs:21-25`) appends the relative path with no check for a dot. `Routes.razor` has no `NotFound`, so an unmatched deep link is the router's default not-found text. `node-route.cs:14-15` and `diagram-route.cs:13-14` already slug every segment because of this constraint. Ganda's intake is a separate plugin; the board scope `/board/TimeWarpEngineering/timewarp.enterprises` is a last segment with a dot followed by more characters, which `nonfile` refuses. Removing `:nonfile` is still a hypothesis until a host requests `_framework/blazor.web.js`, a `_content` file, and `/probe/a.b`. The four texts named in synthesis (the page comment, both Design regions, `documentation/writing-a-plugin.md:110-111`) have to change with that fix.
- Remedy: uphold. Keep the asset request as the measurement that settles the fix. If that request shows the catch-all swallowing a missing asset, `Link` should refuse a path the shell will not serve.

## RR-shell-02

- Independence: different model
- Verdict: Uphold
- Why: `DevToolsPage.razor:37` keys `PluginHost` by `Plugin.Id`, so a sub-path change keeps the same boundary. `PluginHost.OnParametersSet` (`PluginHost.razor:13`) replaces `Context` and does not call `Recover`. `Retry` is the only `Recover` call (`:16`). While `CurrentException` is set, the boundary renders `PluginErrorPanel`, whose text (`PluginErrorPanel.razor:16`) says navigation inside the plugin still works.
- Remedy: uphold. Call `Recover` from `OnParametersSet` when `SubPath` changes.

## RR-shell-03

- Independence: different model
- Verdict: Uphold
- Why: `DevToolsBuilder.Validate` (`dev-tools-builder.cs:34-58`) checks the id, the display name, and the root component, and skips the icon. `PluginIcon.Resolve` (`PluginIcon.razor:12-24`) falls back to Apps when `TryGetInstance` fails. The Design region of `dev-tools-plugin.cs:10-11` says that fallback is deliberate, so this stays an Opportunity. timewarp-ganda `intake-plugin.cs:28` sets `Icon => "Inbox"`. `documentation/writing-a-plugin.md:72` describes the fallback and has to change with the check.
- Remedy: uphold. Resolve the name in `Validate` and delete the fallback branch.

## RR-shell-04

- Independence: different model
- Verdict: Uphold
- Why: `RelatedLinkRequest` (`related-link-request.cs:19-64`) is one class with `RelatedNodeKind` plus nullable `TypeFullName` and `DeclaringFile`. The factories set the right members. `diagrams-related-link-contributor.cs:69-77` still checks the kind and then checks `TypeFullName` for null. A new enum value would fall through to that branch with no compiler error.
- Remedy: uphold. A closed hierarchy with a shared root and key, and delete the enum and the null check.

## RR-shell-05

- Independence: different model
- Verdict: Uphold
- Why: `DevToolsShell.razor:25` cascades `this`. A search of `source/` and `tests/` finds `[CascadingParameter]` only for `DevToolsPluginContext`. Nothing receives the shell.
- Remedy: uphold. Delete the `CascadingValue` and keep its content.

## RR-shell-06

- Independence: different model
- Verdict: Uphold
- Why: `components/_Imports.razor` and `plugins/about/_Imports.razor` are the same ten usings.
- Remedy: uphold. One copy at the project root.

## RR-shell-07

- Independence: different model
- Verdict: Uphold
- Why: `i-dev-tools-builder.cs:7` names `devtools.AddStatePlugin()`. The extension is `AddState` (`state-plugin-builder-extensions.cs:13`). No `AddStatePlugin` exists under `source/` or `tests/`.
- Remedy: uphold. Change the example to `AddState()`.

## RR-state-01

- Independence: different model
- Verdict: Uphold
- Why: `:root` in `tokens.css:8-64` is the dark palette. Light values require `data-theme="light"` (`:66-68`) or a light OS with no explicit theme (`:101-103`). The shell's own tokens are light by default and darken only under `body[data-theme="dark"]` (`devtools-tokens.css`). FluentUI 5.1.0's theme apply sets `data-theme="dark"` or removes the attribute (`k?M.setAttribute("data-theme","dark"):M.removeAttribute("data-theme")` in `Microsoft.FluentUI.AspNetCore.Components.lib.module.js`). `devtools-theme.js` can set `light` on first paint; FluentUI then removes it. On a dark OS the inspector stays on `#10081f`.
- Remedy: uphold. Light palette on `:root`, dark palette on `body[data-theme="dark"]`, and delete the `prefers-color-scheme` copy.

## RR-state-02

- Independence: different model
- Verdict: Revise
- Why: `CollectStores` (`inspector-log.cs:298-311`) sets each store's first sequence from the rows that survived `Trim` and from `LatestByStoreAndState`. `OrderStores` (`:337-347`) sorts that descending, and `StoreSelection.Default` (`store-selection.cs:37-45`) follows the first non-prerender store. After the 500-row cap, two alternating interactive stores swap which one looks newer on every span. An idle snapshot whose sequence is still below the window anchors the older store, because `Touch` keeps the lower index sequence. The finding's "from 502" and "502 changes in 1,000 spans" are one span high: the default holds through span 500 and flips from 501. Deleting `CollectStores`, `Touch`, `StoreWork`, and the `"store\nstate"` key is more than this bug needs.
- Remedy: record each store's first sequence when its first span is appended, and sort on that. The shared per-store record from RR-state-03, RR-state-04, and RR-state-05 can hold that field. It is not required to delete the collectors to stop the flip.

## RR-state-03

- Independence: different model
- Verdict: Uphold
- Why: `LatestByStoreAndState` (`inspector-log.cs:44`) is written in `Note` (`:368-376`) and cleared only in `Clear` (`:242`). `Trim` does not touch it. Each page load of an inspected app adds stores, and each keeps its latest snapshot until Clear. How large one working day gets is still unmeasured, which the finding already says.
- Remedy: uphold the store cap, dropping the oldest store with no visible rows, prerender stores first.

## RR-state-04

- Independence: different model
- Verdict: Uphold
- Why: While paused, `Add` appends to `Pending` and trims it without `Note` (`inspector-log.cs:191-195`). `SetPaused(false)` calls `Note` only for the spans still in `Pending` (`:217-227`). A state whose last change was trimmed never updates the fold. Noting those spans into the visible index during the pause would show them before Resume.
- Remedy: uphold a side map of the latest dropped snapshot, merged on Resume before the surviving pending rows are noted.

## RR-state-05

- Independence: different model
- Verdict: Uphold
- Why: `TryGetPreviousSnapshot` (`inspector-log.cs:138-182`) walks only `Entries`. After the cap, the earlier row is gone, and `Note` has already overwritten the index. `StateDiff.Compare` (`state-diff.cs:55-58`) treats an empty previous as `initial: true`, and `DiffPanel.razor:38-41` says "No earlier snapshot of this state."
- Remedy: uphold storing the index's current snapshot on the row when the span is appended, before `Note` replaces it.

## RR-state-06

- Independence: different model
- Verdict: Uphold
- Why: `StateDiff.Compare` returns `Status.NoSnapshot` when the selected JSON is empty (`state-diff.cs:35-38`). `DiffPanel.razor:18-21` then says to enable `IncludeSnapshots`. `Status.NoChange` (`:71-74`) needs two equal JSON strings. `StateSnapshotRecorder.TryRecord` in timewarp-state returns without a snapshot event on `SnapshotChange.Unchanged`, and the action span is still exported with a null snapshot. The recorder never sends the second copy that would produce "No change."
- Remedy: uphold. When this store already has a snapshot for that state, say no change was recorded. Look in the index, not only the visible rows. Keep the IncludeSnapshots sentence when the state has never had a snapshot.

## RR-state-07

- Independence: different model
- Verdict: Revise
- Why: `TabStrip.razor:18` binds `aria-selected` to a `bool`. Blazor renders a bool attribute as present or omitted, so the selected tab has `aria-selected` with no value and the others omit it. ARIA requires the tokens `true` and `false`. The same plugin already writes those strings for `aria-expanded`. A missing `tabpanel` and missing arrow keys are a separate authoring gap. They are not why the selected state is invisible, and switching the strips to `aria-pressed` is a different control.
- Remedy: write `@(Current == tab.Value ? "true" : "false")` on every tab. Do not add a tabpanel, arrow-key handling, or `aria-pressed` for this bug.

## RR-state-08

- Independence: different model
- Verdict: Uphold
- Why: `InspectorView.Create` (`inspector-view.cs:40-66`) takes the log's lock separately for the selected row, the store list, the fold, the snapshot, and the previous snapshot. `Add` releases the lock before it raises `Changed`. If the selected sequence is trimmed between `TryGetEntry` and `FoldThrough`, `StoreIdOf` returns null and `FoldThrough` (`inspector-log.cs:99-110`) skips its store filter, so every store's rows up to that sequence are folded together. The next ingest renders again, so the window is short.
- Remedy: uphold one locked read, and make `FoldThrough` return nothing when the sequence is no longer in the log.

## RR-state-09

- Independence: different model
- Verdict: Uphold
- Why: `IngestAsync` calls `Add` per span (`span-ingest-endpoint.cs:72-84`), and `Add` raises `Changed` on every unpaused append (`inspector-log.cs:184-204`). `Create` builds `SelectedDiff` on every render (`inspector-view.cs:59`). The log rows have no `@key` (`ActionLogList.razor`). The finding already marks the slowdown as a hypothesis. The repeated work is in the code. `InspectorManifest.SetAll` already raises `Changed` once for a batch.
- Remedy: uphold `AddRange` with one `Changed`, the diff only in the Diff panel, and `@key` on the sequence.

## RR-state-10

- Independence: different model
- Verdict: Uphold
- Why: `MaxBodyBytes` is 1,048,576 (`span-ingest-endpoint.cs:24`) and a body over it is refused before any span is stored. Sixty-four snapshots at the exporter default of 16,384 characters already meet that size before the JSON envelope. Whether an org app emits that batch is still a hypothesis, which the finding says. A refused batch leaves no gap in the inspector.
- Remedy: uphold one shared limit in the export package, splitting a batch that exceeds it, and a refused-post count in this repository.

## RR-state-11

- Independence: different model
- Verdict: Revise
- Why: `SetNodeExpandedActionSet` has no caller. `SelectStoreActionSet` and `FollowDefaultStoreActionSet` are sent only from tests; the picker sends `SelectStoreOption`. `InspectorState.Paused` is read by the loop test, while the toolbar reads `InspectorLog.IsPaused`. `FoldCurrent` and `InspectorManifest.Set` are test-only. `Clear` in the product always passes `true`. `StoreSummary.LatestSequence` and `Trim`'s bool are never read. The listed CSS rules have no matching markup, and the named tokens are unused outside `tokens.css`. `ActionLogEntry.SnapshotKind` is not unread: `tests/timewarp-dev-tools-tests/span-ingest-endpoint.cs` asserts it.
- Remedy: delete the unused actions, the second pause flag, `FoldCurrent`, `Set`, the unread members, the dead CSS, and the unused tokens. Delete `SnapshotKind` only together with that assertion. Point the store tests at `SelectStoreOption`.

## RR-state-12

- Independence: different model
- Verdict: Uphold
- Why: `DetailTab` and `JsonView` are strings, and the handlers ignore any other value. The pin is null, `""`, or an id, plus the `follow:` and `untagged:` markers. `Render` stays a string compared in two places. `WithSequence` (`inspector-log.cs:252-275`) copies every field by hand. The Design note at `:18-19` exists because a field left out of that copy is dropped with no compiler error.
- Remedy: uphold enums for the two tab sets and the render kind, a closed pin type, and `ActionLogEntry` as a record so the sequence update is `with`.

## RR-state-13

- Independence: different model
- Verdict: Uphold
- Why: `--twe-warning` is `#d97706` at `tokens.css:25` and the light block does not override it. `.hint` uses it (`DiffPanel.razor.css:27`, `FoldedStateNode.razor.css:18`, `StatePanel.razor.css:34`). On `#ffffff` that orange is about 3.19 to 1, under the 4.5 the file's header sets for body text. The same class covers every hint, not only the truncation sentence.
- Remedy: uphold a darker light-theme value. `#8a4e08` (`--twe-json-bool`) is the value already chosen for a similar orange.

## RR-state-14

- Independence: different model
- Verdict: Uphold
- Why: `span-ingest-endpoint.cs:114-116` passes any positive `StartTimeUnixMilliseconds` to `DateTimeOffset.FromUnixTimeMilliseconds`, which throws past 253402300799999. `IngestAsync` does not catch it, so the request fails after earlier spans in the batch were already stored. Both exporters set the field from a real `DateTime`, so the trigger stays constructed, as the finding says.
- Remedy: uphold treating an out-of-range value like zero.

## RR-explorer-core-01

- Independence: different model
- Verdict: Uphold
- Why: `DeclarationsAsync` keeps every `BaseTypeDeclarationSyntax` (`repository-map-builder.cs:259`). `ExtensionBlockDeclarationSyntax` is one of those, and `KindOf` (`:320`) prints `extension`. Org repositories contain `extension(...)` blocks, so the block is listed beside its static class.
- Remedy: uphold. Skip `ExtensionBlockDeclarationSyntax`.

## RR-explorer-core-02

- Independence: different model
- Verdict: Uphold
- Why: `RouteSlugSet.Claim` (`repository-map-builder.cs:389`) returns null for a later handwritten type once the slug is taken. `MatchType` (`node-route.cs:180`) returns the first slug hit. The wider claim holds: `DiagramTypeLink.Href` (`diagram-type-link.cs:38-42`) builds the link from that same slug, so a namesake Diagrams picked by project still opens the first one. The Design region says the page never guesses between namesakes.
- Remedy: uphold. Give the later handwritten type its own slug.

## RR-explorer-core-03

- Independence: different model
- Verdict: Uphold
- Why: `FolderEnumerationOptions` is `new()` (`folder-browser.cs:20`), and the default sets `IgnoreInaccessible`. An unreadable start folder then enumerates empty instead of throwing. The page renders that as an empty folder.
- Remedy: uphold. Set `IgnoreInaccessible = false` on that options object.

## RR-explorer-core-04

- Independence: different model
- Verdict: Uphold
- Why: The builder keeps the first project per file (`repository-map-builder.cs:60`) and stores `project.Name` (`:251`). Roslyn names each target of a multi-targeted project `name (tfm)`. The slug keeps the parentheses, so the link and the jump prefix change with the first target framework.
- Remedy: uphold. Use the project file name without its extension. The path is already the group key.

## RR-explorer-core-05

- Independence: different model
- Verdict: Uphold
- Why: `LatestAsync` (`repository-explorer.cs:133`) awaits the task it was given before it reads the newer load. `LoadAsync` passes `CancellationToken.None` (`:257`). The wider claim holds: `DiagramWorkspace.LatestAsync` (`diagram-workspace.cs:116-138`) waits the same way, and its build uses `CancellationToken.None` (`:212`). Open and Reload are disabled while that page is loading, so the overlap is another tab.
- Remedy: uphold the smaller fix. Leave the replaced load running so a success still enters the recent list, and make `LatestAsync` stop waiting when the current load changes. Cancelling in `Start` would drop that recorded success.

## RR-explorer-core-06

- Independence: different model
- Verdict: Uphold
- Why: The builder awaits `ScanProjectAsync` before the next project (`repository-map-builder.cs:74`), and every scan writes one shared dictionary. Anchors and slugs are assigned after the loop. The time a parallel scan would save is unmeasured, which the finding says.
- Remedy: uphold the shape: a limited parallel scan that returns each project's generated sources, then anchors and slugs assigned in order.

## RR-explorer-core-07

- Independence: different model
- Verdict: Uphold
- Why: `ReadFrameworks` (`test-project-rule.cs:34`) repeats the builder's project selection, and `Classify` is called from the tree, the matrix, the route, and the detail pane. A missing key becomes an empty framework list and the path rule applies with no error.
- Remedy: uphold. Store the verdict on the project in `ScanProjectAsync` and delete the second read.

## RR-explorer-core-08

- Independence: different model
- Verdict: Revise
- Why: `NodeSummary.Find` (`repository-tree-view.cs:151`) walks the map again after `RepoExplorerDetail.razor` already holds that `NodePath`. `NodeSummary.PathOf` and `SidebarTree.FocusableCount` have no callers in `source/` or `tests/`. `NodeRouteMatch.IsOverview` and `TestProjectVerdict.Disagrees` are used by tests, so they are not dead.
- Remedy: delete `PathOf` and `FocusableCount`, and build the header from the `NodePath` already in hand. Keep `IsOverview` and `Disagrees`.

## RR-explorer-core-09

- Independence: different model
- Verdict: Uphold
- Why: `readme.md` around the repository chooser omits the recent list. Comments in `solution-repository-loader.cs:2` and `route-rule.cs:9` name the variables `msBuildWorkspace` and `constantOptional`. The code does the work those comments are trying to describe.
- Remedy: uphold. Edit the readme and those comments.

## RR-explorer-ui-01

- Independence: different model
- Verdict: Uphold
- Why: The tree filter is `value` plus `@oninput` (`RepoExplorerTree.razor:282`). The matrix filter is the same pair (`RepoExplorerMatrix.razor:64`). The wider claim holds: `DiagramsPage.razor:330` and `InspectorToolbar.razor:21-22` use that pair too. The jump box and both path boxes use `@bind` with `@bind:event="oninput"` (`RepoExplorerJumpBox.razor`, `RepoExplorerPage.razor:320`, `DiagramsPage.razor:241`). The jump box comment says the `value` plus `@oninput` pattern overwrites newer text. A fast keystroke dispatches, the render writes the old `value`, and the later character is lost.
- Remedy: uphold `@bind:get`, `@bind:set`, and `@bind:event="oninput"` on all four filters.

## RR-explorer-ui-02

- Independence: different model
- Verdict: Uphold
- Why: `repo-explorer-state.browse-folder.cs:34` is `RepoExplorerState.FolderListing = await Task.Run(...)`. The receiver is read before the await, so the setter writes the instance captured at the start. `diagrams-state.browse-folder.cs:7-9` and `:35-36` record the same hazard and assign from a local after the await, which reads the state again. Browse stays enabled during a load (`RepoExplorerPage.razor:322`). A load-status commit during the listing leaves the listing on the discarded clone, and the open page does not change. The handler does not no-op and does not queue.
- Remedy: uphold. Await into a local, then assign, as the Diagrams handler does.

## RR-explorer-ui-03

- Independence: different model
- Verdict: Uphold
- Why: `OnRowKeyDownAsync` (`RepoExplorerTree.razor:237-243`) sets `FocusPending` from `focusKey != rowKey || a fold`. At either end of the tree, `Move` returns the same row, so `FocusPending` becomes false. A repeated Arrow Down in the gap before `showRow` runs clears the pending focus. The outline stays on the previous row.
- Remedy: uphold. When the key neither moves nor folds, leave `FocusPending`, `FocusRestoreOnly`, and `FocusRequestedOnTree` alone.

## RR-explorer-ui-04

- Independence: different model
- Verdict: Uphold
- Why: The jump box calls `NavigateToNode` (`RepoExplorerJumpBox.razor:219`). The page dispatches `FollowRoute` only when the sub-path changed (`RepoExplorerPage.razor:166-169`). `RevealSelectionAsync` (`RepoExplorerTree.razor:133`) returns when the selected key was already seen, so a closed ancestor or a row scrolled away is not brought back.
- Remedy: uphold. A jump opens ancestors and scrolls even when the URL is unchanged.

## RR-explorer-ui-06

- Independence: different model
- Verdict: Uphold
- Why: `Adopt` stores the result and returns when there is no map (`repo-explorer-state.cs:150-158`), so the failed result itself does not clear the filter. The next success compares roots against that map-less result (`:164`) and then clears the filter, the open nodes, and the matrix filter. `OpenAsync` navigates to the base path whenever `SubPath` is non-empty (`RepoExplorerPage.razor:187`), including a failed open. The wider claim holds: `DiagramsPage.razor:125-130` navigates to `/diagrams` after Open with no success check, and Diagrams `Adopt` does not clear `Filter`.
- Remedy: uphold. Remember the last mapped root, and navigate to the overview only after a successful open whose root changed. Idle tabs still must not adopt the failure (RR-diagrams-03).

## RR-explorer-ui-07

- Independence: different model
- Verdict: Uphold
- Why: `repo-explorer-tree.js:37` focuses the filter on `/` unless the event target is a text field. A scope chip is a button, so `/` while the jump box is open moves focus to the filter behind it. Escape then clears the filter and leaves the box open.
- Remedy: uphold. Ignore `/` while an `aria-modal="true"` element is present.

## RR-explorer-ui-08

- Independence: different model
- Verdict: Uphold
- Why: The tree's verb colors (`RepoExplorerTreeRow.razor.css:128` and the rules below) are fixed hex values at `0.75em`. On the dark surface and the dark selected row, most of them are under 4.5 to 1. The detail pane lightens the same four verbs under `body[data-theme="dark"]` (`RepoExplorerDetail.razor.css:238` and below). The tree does not.
- Remedy: uphold. One set of theme tokens, used by both stylesheets.

## RR-explorer-ui-10

- Independence: different model
- Verdict: Uphold
- Why: `RepoExplorerPage.razor:80` awaits the load from `OnInitializedAsync`, and no component under `source/` sets `[StreamRendering]`. The static render waits until that task finishes, so the loading markup is not flushed on the first response. The wider claim holds: `DiagramsPage.razor:51-57` awaits its load the same way, and the interactive page shows only "Loading the repository...".
- Remedy: uphold. During prerender, render the loading line unless the load has already finished.

## RR-explorer-ui-11

- Independence: different model
- Verdict: Uphold
- Why: A project pane calls `TypesTable` for every type (`RepoExplorerDetail.razor:104` and `:536`) with no cap, and the page re-renders that pane on each action. A selected type walks the map again in `ShownRelatedLinkRequest` (`RepoExplorerPage.razor:127` and `:416`) and again in `NodeSummary.Find` (`RepoExplorerDetail.razor:195`). The cost of one keystroke is unmeasured, which the finding says.
- Remedy: uphold the first step: resolve the node once per render and pass it down. Virtualize only if a timed keystroke shows it matters.

## RR-explorer-ui-12

- Independence: different model
- Verdict: Uphold
- Why: `RouteMessage`, `MatrixShown`, `SelectedLabel`, and `SelectedNodeKey` are independent (`repo-explorer-state.cs:82`). The page repeats the matrix-versus-message check at `RepoExplorerPage.razor:126`, `:262`, `:292`, `:415`, and `:423`. The detail pane repeats it in `PaneOf` (`RepoExplorerDetail.razor:95`) and the lookup block (`:194`). A label together with a message is representable.
- Remedy: uphold. Store one closed route result and give each case its own component.

## RR-explorer-ui-13

- Independence: different model
- Verdict: Uphold
- Why: The Change repository button (`RepoExplorerPage.razor:307`) only flips `ChooserOpen`. The popover is `role="dialog"` (`:314-315`). Escape is `@onkeydown` on the panel (`:236`), so it does not run while focus stays on the button. Closing unmounts the panel and nothing returns focus to the button. Diagrams has no popover, so this fix stays in the Repo Explorer.
- Remedy: uphold. Focus the path box on open and the button on close.

## RR-explorer-ui-14

- Independence: different model
- Verdict: Uphold
- Why: `ToggleArea` and `ToggleNode` each flip set membership (`toggle-area.cs:47`, `toggle-node.cs:50`) beside `SetOpen`, which already expresses that flip. The site-path test is the same three checks in `navigate-to-node.cs:35` and `load-related-links.cs:130`. `Bool` is copied in the tree, the tree row, and the jump box.
- Remedy: uphold. Route area clicks through `FoldNode`, make `ToggleNode` call `SetOpen`, and keep one site-path helper.

## RR-explorer-ui-15

- Independence: different model
- Verdict: Uphold
- Why: The `LoadRelatedLinks` comment says a null request clears the answers (`load-related-links.cs:8`). The action constructor throws on null. The page comment says a prerender with no status shows "Loading the repository..." (`RepoExplorerPage.razor:31`), which is the branch RR-explorer-ui-10 never flushes. The readme documents `Ctrl+K` and omits Arrow, Home, End, and `/`.
- Remedy: uphold. Correct the two comments and add those keys to the readme. Fixing RR-explorer-ui-10 makes the prerender sentence true again, as synthesis says.

## RR-diagrams-01

- Independence: different model
- Verdict: Revise
- Why: `NotifyFilter` (`diagram-workspace.cs:230`) omits `DirectoryName`, and `OnFileEvent` (`:273`) keeps a path only when `IsModelFile` says it is a `.cs` file or it is a solution file. A directory path fails that test, so adding `DirectoryName` alone does not update the catalog. The run table in the finding shows the old entry remaining after the rename and a second entry appearing after the next edit. That second row means the edit at the new path was delivered. The sentence "Linux sends none for the files inside" does not match that table. The watch follows the renamed folder; the catalog does not drop the old path.
- Remedy: on a directory rename, drop entries under the old path and read the `.cs` files under the new one. `DirectoryName` is required so the directory event arrives. It is not sufficient by itself.

## RR-diagrams-02

- Independence: different model
- Verdict: Revise
- Why: "Live" is `DiagramCatalog is { LiveReloadMessage: null }` (`DiagramsPage.razor:230-233`), so a result with no catalog does not show it. `StartWatching` sets `LiveReloadMessage` only in the `catch` (`diagram-workspace.cs:246-250`). The `Error` handler (`:240`) only logs. In .NET 11, reaching the inotify watch limit raises `Error` and `EnableRaisingEvents = true` returns, so the page stays "Live". An overflow also raises `Error`, and the runtime restarts the watcher, which comes back onto a stale catalog. `OnFileEvent` (`:268-271`) returns while `SnapshotDiagramCatalogResult` is null, so events from a watcher started before the read are discarded.
- Remedy: on the watch-limit `Error`, set `LiveReloadMessage` and raise `CatalogChanged`. On overflow, reload the catalog. Queue events that arrive before the snapshot exists. Starting the watcher earlier, by itself, drops those events.

## RR-diagrams-03

- Independence: different model
- Verdict: Revise
- Why: `LoadAsync` stores the snapshot and raises nothing (`diagram-workspace.cs:176`). `CatalogChanged` is the live-reread path. `RefreshCatalog` (`refresh-catalog.cs:23-29`) adopts only a newer catalog of the same root, and only when both sides have a catalog. The Repo Explorer's `RefreshLoadStatus` returns unless that page is loading. `Open` writes the requested root before the load finishes, and Reload loads that root, including a mistyped path. An idle tab therefore keeps the old picture, still "Live" on Diagrams, and its Reload opens a path that tab did not type. `Adopt` assigns the result first and returns when the catalog is null (`diagrams-state.cs:82-89`). Adopting a failed load would replace a good picture with the failure. `diagrams-state.cs:8-9` says every circuit sees the singleton choice. `refresh-catalog.cs:6` says a late event must not replace another repository. Both cannot hold for a successful open of a different root.
- Remedy: announce the end of a successful load and let idle tabs of that plugin adopt it. Do not let idle tabs adopt a failed load. Commit the requested root only after success, or Reload keeps using a path that failed. One shared type per plugin for the choice, the load, and the completion event is justified. Forcing Diagrams and Repo Explorer onto one choice is RR-x-01, and the code does not require it.

## RR-diagrams-04

- Independence: different model
- Verdict: Uphold
- Why: `DiagramSlug` (`diagram-route.cs:31-36`) includes the model name. `Reread` keeps the id when the file had one model of that kind. After a sidebar click, `RouteSubPath` is the old slug, so `Adopt` calls `ApplyRoute` (`diagrams-state.cs:91-112`), the old slug misses, and `SelectedId` becomes null. The bare `/diagrams` path skips that match and the id keeps the diagram.
- Remedy: uphold, on the catalog-arrival path. Keep the selection in `Adopt` when that id is still present, then navigate to the new link. A URL the user opened that does not match must still clear the selection.

## RR-diagrams-05

- Independence: different model
- Verdict: Uphold
- Why: `BuildAsync` reads the solution's documents (`diagram-catalog-builder.cs:58`). A live event accepts any `.cs` file under the root that is not under `bin`, `obj`, or a dot folder (`diagram-workspace.cs:273`). Saving a model under `tests/` in a solution that does not include that project adds an entry the next full load will not recreate.
- Remedy: uphold. Accept a live file only when it sits under one of `DiagramCatalog.ProjectPaths`.

## RR-diagrams-06

- Independence: different model
- Verdict: Uphold
- Why: `findElement` (`diagrams-viewport.js:188`) returns the first `[data-id]` match. The sequence renderer writes the lifeline path before the participant box, both with the same id. The outline rule (`DiagramViewport.razor.css:90`) is a descendant selector, so the path gets the glow and the box does not.
- Remedy: uphold. Prefer every `.pele-node` with that exact `data-id`, and use the loose search only when there is none.

## RR-diagrams-07

- Independence: different model
- Verdict: Uphold
- Why: `ModelReading` (`model-reading.cs:13`) has no dependency list. `Reread` replaces entries for the one changed path. A reader that also reads a profile file cannot name that file, so a save of the profile leaves the drawings stale while `LiveReloadMessage` is still null.
- Remedy: uphold. A dependency list on `ModelReading`, and a re-read of the model files that name a changed path.

## RR-diagrams-08

- Independence: different model
- Verdict: Revise
- Why: Both plugins call `IRepositoryLoader.LoadAsync`, and each open can start an MSBuild design-time build. `LoadTypeMap` starts the Repo Explorer load from Diagrams, and the related-link contributor starts the Diagrams load from a type pane. The folder-browser markup matches. The chooser does not: the Repo Explorer adds a recent list and a popover (`RepoExplorerPage.razor:313-348`), and `DiagramsPage.razor:237` does not. `diagrams-options.cs:6-9` says the page can choose another repository and Diagrams keeps that choice to itself.
- Remedy: cache one loader result per root so the second build disappears when the roots match, and share the folder browser. Do not merge the two choosers. The `LatestAsync` wait stays with RR-explorer-core-05.

## RR-diagrams-09

- Independence: different model
- Verdict: Revise
- Why: Page actions clone state, and `SetFilter` is one action per keystroke. `RepositoryMap` is `[CloneShared]` (`diagrams-state.cs:60`). `DiagramCatalogResult` (`:36`) and `CollapsedKinds` (`:50`) are not. `CollapsedKinds` is an `ImmutableHashSet<DiagramKind>`, so sharing only the catalog still reconstructs each kind. The Repo Explorer map is cloned the same way (`repo-explorer-state.cs:58`). The 3.0 ms measurement is the Repo Explorer's, from the finding, and was not remeasured here.
- Remedy: mark `DiagramCatalogResult`, `CollapsedKinds`, and `RepositoryExplorerResult` `[CloneShared]`. The synthesis line that names only the catalog and the explorer result leaves `CollapsedKinds` copying.

## RR-diagrams-10

- Independence: different model
- Verdict: Uphold
- Why: `DiagramSourcePane.razor:19` highlights by line number in `DiagramEntry.Source`. A diagnostic whose path is another file highlights that line in the entry's file, or misses when the reported line is 0.
- Remedy: uphold. Highlight only a diagnostic whose path is the entry's file.

## RR-diagrams-11

- Independence: different model
- Verdict: Uphold
- Why: `BuildAsync` does not catch `Read` (`diagram-catalog-builder.cs:177` and `:240`). The caller turns any exception into one message and no catalog (`diagram-workspace.cs:216-219`). On a live batch, one throw returns before the snapshot is replaced, so earlier files in that batch are dropped too.
- Remedy: uphold. Catch around each `Read` and record an error diagnostic for that file. Leave cancellation outside that catch.

## RR-diagrams-12

- Independence: different model
- Verdict: Revise
- Why: No platform code reads `IDiagramModelReader.DiagramKind` or `ISolutionDiagramReader.DiagramKind`. `IsWatching` and `DiagramWorkspace.RepositoryRoot` are read from tests only. `DiagramsOptions.RepoExplorerRepositoryRootKey` (`diagrams-options.cs:21`) repeats `RepoExplorer:RepositoryRoot`. The root checks are not four copies of one comparer: the type link, the contributor, and `RepositoryExplorer` trim and ignore case off Linux, while `refresh-catalog.cs:25`, `repo-explorer-state.cs:164`, and `RepoExplorerPage.razor:336` compare raw ordinal text. `DiagramEntry.IsTestPath` repeats only the `tests/` folder rule. `TestProjectRule.IsTestPath` also treats a project name ending in `-tests`.
- Remedy: delete the two unread interface members and the repeated key. One shared root comparer has to be the trim-and-case policy, or the three ordinal call sites stay wrong off Linux. Keep the project-name clause on the test-project rule.

## RR-diagrams-13

- Independence: different model
- Verdict: Uphold
- Why: `diagram-route.cs:12-13` says a solution diagram has no file. The builder gives it the `.slnx` path. The catalog comment says `Version` grows by one with each catalog; the live loop increments once per file. The readme says the plugin never runs the repository's code; `SolutionRepositoryLoader` runs an MSBuild design-time build.
- Remedy: uphold. Correct those passages.

## RR-delivery-01

- Independence: different model
- Verdict: Uphold
- Why: `workflow.yml:117-123` says ".NET 11 is at RC until GA" and sets `dotnet-version: '11.0.x'` with `dotnet-quality: 'preview'`. .NET 11 GA is 11.0.0 (2026-11-10); the latest SDK on this date is 11.0.101. `source/Directory.Build.props:19` and `tests/Directory.Build.props` set `SuppressNETCoreSdkPreviewMessage` and do not pin an SDK. A preview quality band still selects the RC.
- Remedy: uphold. Delete `dotnet-quality: 'preview'` and the RC comment, and delete `SuppressNETCoreSdkPreviewMessage` in both props files.

## RR-delivery-02

- Independence: different model
- Verdict: Revise
- Why: The push trigger (`workflow.yml:10-33`) is an allow list. `kanban/**` is absent, which matches the comment that a kanban-only push does not rebuild. `.tools/**` is also absent, and `tools/**` does not match it. `nuget.config` and `install-ganda.cs` are on the list and are not in the tree. The release guard exempts only the `kanban/` prefix and otherwise fails when the commit has no successful `workflow.yml` run with a Packages artifact. Merge `d99b5e4` renamed `.timewarp/` paths to `.tools/timewarp/` and did not change `kanban/`. There is no `v1.0.0-beta.7` tag. A later green commit can still be released. That commit could not.
- Remedy: `paths-ignore: ['kanban/**']`, so the filter matches the guard's only exemption. Drop the allow list, including the paths that are not in the tree.

## RR-delivery-03

- Independence: different model
- Verdict: Uphold
- Why: `CleanAsync` (`build-command.cs:65-68`) calls `DotNet.Clean()` with no configuration. `BuildAsync` (`:76-80`) passes `WithConfiguration("Release")`. With no configuration set, clean targets the default Debug output and leaves the Release output in place.
- Remedy: uphold. Pass Release to clean, or call the clean that deletes `bin` and `obj`.

## RR-delivery-04

- Independence: different model
- Verdict: Uphold
- Why: `verify-samples-command.cs:22-28` prints "Verifying samples...", a TODO, and "Samples verified successfully!", then returns success. The workflow's `workflow` command does not call it. There is no `samples/` directory.
- Remedy: uphold. Delete the command, or print that there are no samples and do not claim success.

## RR-delivery-05

- Independence: different model
- Verdict: Revise
- Why: `workflow-release-command.cs` and `workflow-release-steps.cs` are the release pipeline in this repo, and nothing here tests them. The same `CheckTagPinAsync` body is in the dev CLI of 14 org master checkouts (amuru, contracts, ramani, Roslynk, dev-tools, nuru, muundo, ganda, pele, builder, state, taratibu, terminal, multiavatar), not twelve. The git, `gh`, and push steps are the copy. Tag checks and package-set comparison already live in `TimeWarp.Nuru.DevCli`.
- Remedy: move the release steps into `TimeWarp.Nuru.DevCli` and delete this copy. The count is 14.

## RR-delivery-06

- Independence: different model
- Verdict: Uphold
- Why: `tools/dev-cli/source/Directory.Build.props` is the only file in that folder and sets `<Version>1.0.0-beta.5</Version>`. MSBuild applies that file only at or below its directory, and there is no project there. The version the pack uses is `source/Directory.Build.props` (`1.0.0-beta.9`).
- Remedy: uphold. Delete the file.

## RR-delivery-07

- Independence: different model
- Verdict: Uphold
- Why: The five `oracle-ci-fix-*.prompt.md` files and `read-oracle-logs.txt` are tracked at the root. `.gitignore:438` ignores `oracle-*.log` only.
- Remedy: uphold. Delete the six files and ignore `oracle-*.prompt.md`.

## RR-delivery-08

- Independence: different model
- Verdict: Uphold
- Why: CI run 51235996498 logs 47 `TWA0023` and 18 `TWA0053`, 65 in total, all under `tools/dev-cli`. `tools/dev-cli/Directory.Build.props` does not set `TreatWarningsAsErrors` and does not import `source/Directory.Build.props`, which does. The dev CLI is not in the solution, so `dev build` does not compile it.
- Remedy: uphold. Fix the names and comments, then set `TreatWarningsAsErrors`. Removing the release copy (RR-delivery-05) drops 27 of the 65 first.

## RR-delivery-09

- Independence: different model
- Verdict: Uphold
- Why: `source/Directory.Build.props:23-32` sets package metadata and does not set `DebugType`, `IncludeSymbols`, or a symbol package. The published beta.9 packages in the NuGet cache are the assemblies without a shipped pdb.
- Remedy: uphold. Add `<DebugType>embedded</DebugType>`.

## RR-delivery-10

- Independence: different model
- Verdict: Uphold
- Why: `inputs.mode == 'release' && inputs.confirm == 'release'` is repeated at `workflow.yml:132`, `:147`, `:158`, and `:167`. The run step (`:149-155`) has three branches that differ by `--mode release` and `--api-key`. `PushPackagesAsync` already reads `NUGET_API_KEY` from the environment. The workflow sets `NUGET_LOGIN_API_KEY` instead, so the branches exist to pass the key.
- Remedy: uphold. One job-level condition, and set `NUGET_API_KEY` in the step environment.

## RR-delivery-11

- Independence: different model
- Verdict: Uphold
- Why: `Directory.Packages.props:27` adds `YamlDotNet` with `VersionOverride` only when `$(MSBuildProjectName)` is `timewarp-dev-tools-hosting`. The Hosting project file does not mention the package. A rename makes the condition false and drops the reference with no error.
- Remedy: uphold. A normal `PackageVersion` plus a `PackageReference` in the Hosting project.

## RR-delivery-12

- Independence: different model
- Verdict: Uphold
- Why: `readme.md:42` and `documentation/writing-a-plugin.md:171` say the architecture template host still has to add `TimeWarp.DevTools.State`, and that the older State packages stay until then. That host calls `AddState()`. `writing-a-plugin.md:119` does not say the shell passes plugin assemblies to `AddTimeWarpState`. `workflow-command.cs:7` names four packages; six are packed. Line 22 names `.timewarp/dev.jsonc`, which is the last fallback after `.tools/timewarp/dev-cli/dev.jsonc`. `global-usings.cs:19` points at a Design note that is not in `dev.cs`.
- Remedy: uphold. Edit those texts. RR-x-02's deletion is what makes the "packages stay" sentence false; this finding is the sentence.

## RR-tests-01

- Independence: different model
- Verdict: Uphold
- Why: The cited `GoBackAsync`, `GoForwardAsync`, and `WaitForURLAsync` calls (`diagrams-deep-links.browser.cs:197` and `:200`, and the explorer files) do not pass `WaitUntil`. Playwright's default is `load`. Sidebar and history changes go through `NavigationManager.NavigateTo`, which does not reload the document, so no `load` event fires. `repo-explorer-jump.browser.cs` already waits with `Commit` and polls `location.pathname`. The other files still wait for `load`. That is the intermittent red run.
- Remedy: uphold. Use `Commit` for Back and Forward and poll `location.pathname`, as the jump file does.

## RR-tests-02

- Independence: different model
- Verdict: Revise
- Why: `WaitForSelectedAsync` (`diagrams-deep-links.browser.cs:306`) filters `[data-qa=diagrams-selected-name]` with `HasText`. Playwright treats a string `HasText` as a case-insensitive substring. The fixtures are `door` and `door-parts`, so a wait for `door` succeeds while `door-parts` is still selected. After Forward, the test checks the URL and then only that wait (`:205-207`). The same helper is in `repo-explorer-related-links.browser.cs:259`. The bUnit compare is exact, and it is `diagrams-deep-links.render.cs:307` (`TextContent.ShouldBe`), not lines 271-283.
- Remedy: one shared helper that uses exact text (`ToHaveTextAsync`). Keep the nested fixture names.

## RR-tests-03

- Independence: different model
- Verdict: Uphold
- Why: Browser files repeat `WaitForHostAsync`, `RoutedPage`, and `RepoRoot`. Loader types and `AddProject` are copied across runfiles. `diagram-catalog.reread.cs:17` says the loader is copied because each runfile compiles alone, while the file already references shared projects. `repo-explorer-progress.render.cs:173` is a `WaitForAssertionAsync` among a large set of synchronous waits.
- Remedy: uphold. One non-packable test support project, and make the shared wait asynchronous.

## RR-tests-04

- Independence: different model
- Verdict: Uphold
- Why: `state-plugin.render.cs:60` checks prerender HTML for the inspector, the filter, and the empty state, and does not render a recorded action. `action-log-list.columns.cs:52` compares markup text. Its Design region (`action-log-list.columns.cs:14-15`, not the state-plugin file) says the page needs a circuit and a log, so the check is the markup. No test renders the inspector with a filled log.
- Remedy: uphold. One bUnit file that fills the log and then selects, switches tabs, filters, and pauses.

## RR-tests-05

- Independence: different model
- Verdict: Uphold
- Why: Two tests parse `project.assets.json` (`dev-tools-contract.references.cs:33`, `repo-explorer.references.cs:55`). The State, Diagrams, and Repo Explorer plugin tests read `program.cs` and the project file as text. A reference that violates an intended edge and is not in those strings does not fail. `architecture.md` marks several of those edges as proposed or partial.
- Remedy: uphold. One table-driven check of the project and package edges, then delete the text copies.

## RR-tests-06

- Independence: different model
- Verdict: Uphold
- Why: `store-badge.label.cs:43` compares `StoreBadge.Hue` to a second call in the same process, so a per-process seed would still pass. `diagram-catalog.reread.cs:186` replaces a string with itself before the real edit. `diagrams-host.browser.cs:218` waits a fixed 100 ms. `tests/.gitkeep` is an empty tracked file in a directory that is not empty.
- Remedy: uphold. Compare the hue to a fixed number, delete the no-op replace, poll the scale, and delete `.gitkeep`.

## RR-x-01

- Independence: different model
- Verdict: Revise
- Why: Each plugin keeps its own requested root (`diagram-workspace.cs` and `repository-explorer.cs`). `LoadTypeMap` (`diagrams-state.load-type-map.cs:38`) reads the Repo Explorer map once and does not subscribe to a later change. Links are then omitted when the roots differ (`diagrams-related-link-contributor.cs:64`, `DiagramsPage.razor:79`), with no line that says why. That silence is real. `diagrams-options.cs:6-9` says both plugins start on the same repository, the page can choose another, and Diagrams keeps that choice to itself. The contributor's design says another repository answers with no links. The 31-second figure is task 024's measurement, not remeasured here. `Adopt` would replace a good catalog or map if a failed open were pushed at idle tabs.
- Remedy: show a line that names the other plugin's repository, and do not start the map load when the roots already differ. Do not merge the two choices. The duplicated loader and the per-plugin completion event belong with RR-diagrams-08 and RR-diagrams-03.

## RR-x-02

- Independence: different model
- Verdict: Uphold
- Why: timewarp-state master `3c65f84e` still has `source/timewarp-state-devtools/`. `inspector-log.cs`, `store-selection.cs`, `inspector-view.cs`, `DiffPanel.razor`, and `TabStrip.razor` differ from the copies in this repo by the namespace line, so RR-state-02 through RR-state-08 are in that tree at the same lines. The architecture host references `TimeWarp.DevTools.State` and calls `AddState()`. Searched masters do not reference `TimeWarp.State.DevTools.App` or `.Hosting` as a package. The hosting and app readmes still say those packages stay until this package is published and that host uses it. Both have happened.
- Remedy: uphold. Delete the older inspector and its two packages in timewarp-state, then correct the sentence RR-delivery-12 names.

## Round 2

Round 1 revised these findings. Round 2 challenges the corrected claim, by a challenger other than grok-4.7 / 4179438f-6d3b-5c49-92bc-a569d69ac5df:

RR-state-02, RR-state-07, RR-state-11, RR-explorer-core-08, RR-diagrams-01, RR-diagrams-02, RR-diagrams-03, RR-diagrams-08, RR-diagrams-09, RR-diagrams-12, RR-x-01, RR-delivery-02, RR-delivery-05, RR-tests-02.

No misses were raised. Every other open finding is Uphold and waits for disposition.

Status: complete
