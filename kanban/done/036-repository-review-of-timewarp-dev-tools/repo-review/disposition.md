# Disposition

- Written by: claude-opus-5-6 / ef1f9dae-7283-478b-9847-66987091b764, 2026-12-26. This session wrote every row below.
- Independence: this session raised and challenged none of the findings. The model that raised them all is also
  claude-opus-5-6, in other sessions.
- Input: the host's `Verified` receipts in `state.md`. Round 1 is grok-4.7 / 4179438f-6d3b-5c49-92bc-a569d69ac5df, in
  `challenge/round-1/grok-4.7-4179438f-6d3b-5c49-92bc-a569d69ac5df.md`, under a heading per ID. Round 2 is gpt-6.3-astra, one file per ID in `challenge/round-2/`.
- Snapshot: the source checkout has no change outside `kanban/` since the reviewed revision in `scope.md`.

Both challengers are different models from the one that raised the findings. This step ran no build or test.

## Result

| Verdict | Violation | Opportunity | Total |
|---------|-----------|-------------|-------|
| Accept | 27 | 35 | 62 |
| Revise | 7 | 7 | 14 |
| Reject | 0 | 0 | 0 |
| Escalate | 0 | 0 | 0 |
| Total | 34 | 42 | 76 |

- Every one of the 76 open findings has a receipt, so none is `unverified`.
- Not double-checked: 0. Correction not confirmed: 0. Six corrections come from round 2 itself (RR-diagrams-02,
  RR-diagrams-03, RR-diagrams-08, RR-diagrams-12, RR-delivery-05, RR-tests-02). The round cap means nobody challenged that
  final wording.
- Open decisions: none. Synthesis asked whether the two plugins should share one choice of repository. Both rounds say no, and
  `diagrams-options.cs:6-9` says the same (RR-x-01).
- Merged, with no verdict of their own: RR-explorer-ui-05 (see RR-diagrams-03) and RR-explorer-ui-09 (see RR-diagrams-09).

## Accepted

Round 1 upheld each of these. The finding text is the boundary file's, or `synthesis.md` for RR-x-02, together with
"Findings that apply more widely" in `synthesis.md`.

| ID | Kind | Verdict | Rationale |
|----|------|---------|-----------|
| RR-shell-01 | Violation | Accept | `DevToolsPage.razor:4` uses `:nonfile`, so a last segment such as `timewarp.enterprises` is refused, while `DevToolsPluginContext.Link` builds it without a check. Upheld with one condition: before `:nonfile` is removed, request `_framework/blazor.web.js`, a `_content` file, and `/probe/a.b` from a host. If a missing asset then reaches the page, `Link` must refuse the path instead. |
| RR-shell-02 | Violation | Accept | `PluginHost.razor:13` never calls `Recover`, and `DevToolsPage.razor:37` keys the host by plugin id only. The error panel therefore survives navigation that its own text says still works. |
| RR-shell-03 | Opportunity | Accept | `dev-tools-builder.cs:34-58` checks the id, name, and root component but not the icon. The fallback is a stated design choice (`dev-tools-plugin.cs:10-11`), so this stays an Opportunity. The guide's line 72 changes with it. |
| RR-shell-04 | Opportunity | Accept | `diagrams-related-link-contributor.cs:69-77` checks the kind and then a nullable member. A new kind would fall through with no compiler error. |
| RR-shell-05 | Opportunity | Accept | `DevToolsShell.razor:25` cascades itself. The only cascading parameter in `source/` and `tests/` is `DevToolsPluginContext`. |
| RR-shell-06 | Opportunity | Accept | Both `_Imports.razor` files hold the same ten usings. |
| RR-shell-07 | Opportunity | Accept | The extension method is `AddState` (`state-plugin-builder-extensions.cs:13`). `AddStatePlugin` does not exist. |
| RR-state-01 | Violation | Accept | `tokens.css:8-64` is dark by default. FluentUI removes `data-theme` for the Light theme, so on a dark OS neither light rule applies. |
| RR-state-03 | Violation | Accept | `inspector-log.cs:44` is written in `Note` and emptied only by `Clear`; `Trim` leaves it alone. How large it gets in a working day is not measured. |
| RR-state-04 | Violation | Accept | While paused, `Add` trims `Pending` without calling `Note` (`inspector-log.cs:191-195`), so Resume never sees the dropped snapshots. |
| RR-state-05 | Violation | Accept | `TryGetPreviousSnapshot` reads only the visible rows (`inspector-log.cs:138-182`). After trimming, the Diff tab reports a first snapshot that was not the first. |
| RR-state-06 | Violation | Accept | The recorder sends no snapshot when nothing changed. `DiffPanel.razor:18-21` then tells the user to enable `IncludeSnapshots`, which is already on. |
| RR-state-08 | Violation | Accept | `InspectorView.Create` takes the lock five times (`inspector-view.cs:40-66`). A trim between two of them makes `FoldThrough` skip its store filter. The next render corrects it. |
| RR-state-09 | Opportunity | Accept | The repeated work is in the code: one `Changed` per span (`span-ingest-endpoint.cs:72-84`), a diff on every render, and rows without `@key`. That it feels slow is a hypothesis. |
| RR-state-10 | Opportunity | Accept | A body over 1 MiB is refused before any span is stored (`span-ingest-endpoint.cs:24`), and nothing in the inspector says so. Whether an org app sends such a batch is a hypothesis. |
| RR-state-12 | Opportunity | Accept | `DetailTab`, `JsonView`, the render kind, and the pinned store are strings, and `WithSequence` (`inspector-log.cs:252-275`) copies every field by hand. |
| RR-state-13 | Opportunity | Accept | `#d97706` on white is about 3.19 to 1, below the 4.5 that the file's header asks for. The light theme does not override it. |
| RR-state-14 | Violation | Accept | `span-ingest-endpoint.cs:114-116` throws for an out-of-range time after earlier spans are stored. The trigger is constructed: both exporters set the field from a real `DateTime`. |
| RR-explorer-core-01 | Violation | Accept | `repository-map-builder.cs:259` keeps every `BaseTypeDeclarationSyntax`, which includes `extension` blocks. |
| RR-explorer-core-02 | Violation | Accept | `RouteSlugSet.Claim` gives the later type no slug, and `MatchType` returns the first match. Upheld for Diagrams too: `diagram-type-link.cs:38-42` builds its link from the same slug. |
| RR-explorer-core-03 | Violation | Accept | `folder-browser.cs:20` uses default options, which skip a folder that cannot be read instead of throwing. |
| RR-explorer-core-04 | Violation | Accept | Roslyn names each target `name (tfm)`, and `repository-map-builder.cs:251` stores that name, so the link depends on the first target framework. |
| RR-explorer-core-05 | Opportunity | Accept | `LatestAsync` waits for the replaced load before it looks at the newer one. Upheld for `diagram-workspace.cs:116-138` too. Use the smaller fix: stop waiting when the current load changes, and let the old load finish so that it still enters the recent list. |
| RR-explorer-core-06 | Opportunity | Accept | `repository-map-builder.cs:74` awaits each project in turn. The time a parallel scan would save is not measured, so measure it first. |
| RR-explorer-core-07 | Opportunity | Accept | `ReadFrameworks` repeats the builder's project selection, and a missing key falls back to the path rule with no error. |
| RR-explorer-core-09 | Opportunity | Accept | The readme omits the recent list, and two comments name variables instead of what they describe. |
| RR-diagrams-04 | Violation | Accept | The link contains the model name, so a rename no longer matches and `ApplyRoute` clears the selection (`diagrams-state.cs:91-112`). Fix only the catalog-arrival path; a wrong URL that the user opened must still clear it. |
| RR-diagrams-05 | Violation | Accept | A full load reads the solution's documents, but a live event accepts any `.cs` file under the root (`diagram-workspace.cs:273`). |
| RR-diagrams-06 | Violation | Accept | `diagrams-viewport.js:188` returns the first element with the id, and the lifeline is written before the box. |
| RR-diagrams-07 | Opportunity | Accept | `ModelReading` has no list of files it depends on, so saving such a file leaves the drawing old while the page says "Live". |
| RR-diagrams-10 | Opportunity | Accept | `DiagramSourcePane.razor:19` matches on line number only, so a diagnostic in another file marks the wrong line. |
| RR-diagrams-11 | Opportunity | Accept | No `Read` call is guarded (`diagram-catalog-builder.cs:177,240`). One exception ends the load or drops the whole live batch. Cancellation must stay outside the new catch. |
| RR-diagrams-13 | Opportunity | Accept | The builder gives a solution diagram a `.slnx` path, `Version` grows once per file, and loading runs a design-time build. The texts say otherwise. |
| RR-explorer-ui-01 | Violation | Accept | All four filters pair `value` with `@oninput`, so a render can write back older text. The jump box was already changed for this reason. |
| RR-explorer-ui-02 | Violation | Accept | `repo-explorer-state.browse-folder.cs:34` reads the state before the await, so the listing can land on a discarded copy. The Diagrams handler already avoids this and explains why. |
| RR-explorer-ui-03 | Violation | Accept | At the end of the tree, a repeated key clears `FocusPending` (`RepoExplorerTree.razor:237-243`) before the pending focus is applied. |
| RR-explorer-ui-04 | Violation | Accept | The page acts only when the URL changes (`RepoExplorerPage.razor:166-169`), and the tree skips a key it has already shown. |
| RR-explorer-ui-06 | Violation | Accept | The next success is compared with a result that has no map (`repo-explorer-state.cs:164`), which clears the filter and open nodes. Upheld for Diagrams for the lost link only (`DiagramsPage.razor:125-130`). |
| RR-explorer-ui-07 | Violation | Accept | `repo-explorer-tree.js:37` ignores `/` only in text fields. A scope chip in the jump box is a button. |
| RR-explorer-ui-08 | Violation | Accept | The tree's verb colors are fixed values, mostly under 4.5 to 1 on dark surfaces. The detail pane already lightens the same four verbs. |
| RR-explorer-ui-10 | Opportunity | Accept | `RepoExplorerPage.razor:80` awaits the whole load, and nothing uses streaming rendering. Upheld for `DiagramsPage.razor:51-57` too. |
| RR-explorer-ui-11 | Opportunity | Accept | The pane draws every type with no limit, and a selected type is looked up several times per render. Resolve the node once first. Virtualize only if a timed keystroke shows the need. |
| RR-explorer-ui-12 | Opportunity | Accept | Four independent members decide the pane, and seven places repeat the checks. A label together with a message can be represented. |
| RR-explorer-ui-13 | Opportunity | Accept | Escape is handled only inside the panel, focus stays on the button, and nothing returns focus on close. |
| RR-explorer-ui-14 | Opportunity | Accept | `ToggleArea` and `ToggleNode` repeat `SetOpen`, the site-path test exists twice, and `Bool` exists three times. |
| RR-explorer-ui-15 | Opportunity | Accept | The action throws on a null request that its comment allows, and the readme omits the tree keys. Fixing RR-explorer-ui-10 makes the prerender comment true again. |
| RR-delivery-01 | Violation | Accept | `workflow.yml:117-123` still asks for preview quality, although .NET 11 was released on 2026-11-10. Upheld for `tests/Directory.Build.props` too. |
| RR-delivery-03 | Violation | Accept | `build-command.cs:65-68` cleans with no configuration, and the build then uses Release. |
| RR-delivery-04 | Violation | Accept | `verify-samples-command.cs:22-28` prints a TODO and then success. There is no `samples/` folder, and nothing calls the command. |
| RR-delivery-06 | Opportunity | Accept | No project sits at or below that folder, and its version (beta.5) differs from the real one (beta.9). |
| RR-delivery-07 | Opportunity | Accept | The six files are tracked, and `.gitignore:438` covers only `oracle-*.log`. |
| RR-delivery-08 | Opportunity | Accept | CI run 51235996498 logs 65 warnings, all in `tools/dev-cli`. Replacing the local release code (RR-delivery-05) removes 27 of them. |
| RR-delivery-09 | Opportunity | Accept | `source/Directory.Build.props:23-32` sets no symbol option, and the published beta.9 packages contain no pdb. |
| RR-delivery-10 | Opportunity | Accept | The condition appears at `workflow.yml:132,147,158,167`. `PushPackagesAsync` already reads `NUGET_API_KEY`, but the workflow sets another name. |
| RR-delivery-11 | Opportunity | Accept | The `YamlDotNet` reference depends on a project name in `Directory.Packages.props:27`. Renaming the project would drop it with no error. |
| RR-delivery-12 | Opportunity | Accept | The architecture host already calls `AddState()`, six packages are packed and not four, and two comments point at the wrong place. The "packages stay" sentence also depends on RR-x-02. |
| RR-tests-01 | Violation | Accept | The cited calls wait for `load`, which in-page navigation does not raise. `repo-explorer-jump.browser.cs` already uses `Commit` and polls the path. |
| RR-tests-03 | Opportunity | Accept | Browser helpers, loader types, and `AddProject` are copied between runfiles, although a runfile can reference a shared project. |
| RR-tests-04 | Opportunity | Accept | `state-plugin.render.cs:60` checks only the empty page, and `action-log-list.columns.cs:52` compares markup text. |
| RR-tests-05 | Opportunity | Accept | Two tests read `project.assets.json` and three search text, so a forbidden reference outside those strings passes. |
| RR-tests-06 | Opportunity | Accept | The hue test compares two calls in one process, one replace changes nothing, one wait is a fixed 100 ms, and `.gitkeep` is in a folder with files. |
| RR-x-02 | Opportunity | Accept | The older copy in timewarp-state (`3c65f84e`) differs only by namespace, and both conditions for removing it are met. The deletion belongs in that repository. |

## Revised

The text here replaces the earlier wording, and recommendations use it.

### RR-state-02

- **Verdict:** Revise. Round 1 corrected the numbers and reduced the fix. Round 2 upheld that.
- **Challenge:** round 1 Revise; round 2 Uphold, `challenge/round-2/rr-state-02.md`
- **Corrected finding:** Violation. The log keeps 500 rows. With two interactive stores sending spans in turn, the default store is stable through span 500 and changes on every span from 501. An older retained snapshot can prevent it.
- **Fix:** Record each store's first sequence when its first span arrives, sort on that, and reset it on Clear. Rewriting the collectors is optional.
- **Recurrence:** A test that alternates two stores past the cap and checks that the default does not change.

### RR-state-07

- **Verdict:** Revise. Round 1 narrowed the fix. Round 2 upheld that.
- **Challenge:** round 1 Revise; round 2 Uphold, `challenge/round-2/rr-state-07.md`
- **Corrected finding:** Violation. `TabStrip.razor:18` binds `aria-selected` to a bool, so Blazor writes an empty attribute or none. Both users of the strip, `Inspector.razor` and `StatePanel.razor`, are affected.
- **Fix:** Write `"true"` or `"false"` on every tab. Arrow keys, a tab panel, and `aria-pressed` are not part of this finding.
- **Recurrence:** A render test that changes tabs and checks both values.

### RR-state-11

- **Verdict:** Revise. Round 1 found that a test asserts `SnapshotKind`. Round 2 upheld the revised list.
- **Challenge:** round 1 Revise; round 2 Uphold, `challenge/round-2/rr-state-11.md`
- **Corrected finding:** Opportunity. Three actions, the second pause flag, `FoldCurrent`, `InspectorManifest.Set`, the unread members, the unmatched CSS rules, and 13 tokens have no use in the product. Some are used only by tests.
- **Fix:** Delete them. Remove `SnapshotKind` together with its assertion (`span-ingest-endpoint.cs:227` in the tests) and its copy at `inspector-log.cs:267`. Keep `StoreWork.LatestSequence`, which is read; remove only `StoreSummary.LatestSequence`. Move the store tests to `SelectStoreOption`, using `StoreOptionUntagged` for an empty store id.
- **Recurrence:** None beyond the compiler once the members are gone.

### RR-explorer-core-08

- **Verdict:** Revise. Round 1 found two of the listed members in use by tests. Round 2 upheld that.
- **Challenge:** round 1 Revise; round 2 Uphold, `challenge/round-2/rr-explorer-core-08.md`
- **Corrected finding:** Opportunity. `RepoExplorerDetail.razor:195-197` finds the node, and `NodeSummary.Find` then searches for it again. `NodeSummary.PathOf` and `SidebarTree.FocusableCount` have no callers.
- **Fix:** Delete those two members and build the header from the `NodePath` already found. Keep `IsOverview` and `Disagrees`.
- **Recurrence:** None needed.

### RR-diagrams-01

- **Verdict:** Revise. Round 1 showed that the first fix was not enough. Round 2 upheld that.
- **Challenge:** round 1 Revise; round 2 Uphold, `challenge/round-2/rr-diagrams-01.md`
- **Corrected finding:** Violation. The watcher does not ask for folder events (`diagram-workspace.cs:230`), and `OnFileEvent` would drop a folder path anyway. After a rename the old entries stay, and the next edit adds the new path beside them.
- **Fix:** Ask for folder events, remove the entries under the old folder, and read the model files under the new one.
- **Recurrence:** One test that renames a folder and then edits a file in it.

### RR-diagrams-02

- **Verdict:** Revise. Both rounds revised the fix. Round 2's text is used. Read here: `refresh-catalog.cs:23-29` ignores a catalog whose version has not grown.
- **Challenge:** round 1 Revise; round 2 Revise, `challenge/round-2/rr-diagrams-02.md`
- **Corrected finding:** Violation. The watcher's `Error` handler only logs (`diagram-workspace.cs:240`), so an old catalog can still be marked "Live".
- **Fix:** Publish a catalog with a higher version that carries the warning, including for errors during startup. Reload after an overflow, and queue changes that arrive during the first read. Setting the message and raising `CatalogChanged` is not enough.
- **Recurrence:** Tests of both the workspace result and the indicator on the page.

### RR-diagrams-03

- **Verdict:** Revise. Both rounds revised the fix. Round 2's text is used, and one part of round 1 is overruled (see below).
- **Challenge:** round 1 Revise; round 2 Revise, `challenge/round-2/rr-diagrams-03.md`
- **Corrected finding:** Violation, in both plugins. An idle tab does not show the current repository or the result of the last load, whether the load worked or failed. Its Reload then opens a repository that its user did not choose.
- **Fix:** Raise a completion event in each plugin for every load, including failures, and check its generation. After a success, idle tabs adopt the result. After a failure, they keep their view and mark it as out of date; round 2 allows this or adopting the failure, and round 1 argues against adopting it. Keep the tested rule that a failed path stays chosen.
- **Recurrence:** Tests of a successful and a failed Open across two circuits.

### RR-diagrams-08

- **Verdict:** Revise. Both rounds revised the fix. Round 2's text is used.
- **Challenge:** round 1 Revise; round 2 Revise, `challenge/round-2/rr-diagrams-08.md`
- **Corrected finding:** Opportunity. Both plugins load the same solution separately (`diagram-catalog-builder.cs:51-66`, `repository-explorer.cs:257`), so two first loads can repeat a design-time build. Only the folder browser is the same in both pages. The recent list and the popover belong to the Repo Explorer.
- **Fix:** Share the load through one owner that manages the workspace's lifetime and drops it on Open or Reload. A cache keyed only by root is not safe, because the result is disposable and can go stale. Share the folder browser, and keep each plugin's own choice of repository.
- **Recurrence:** A test that counts loads when both plugins open the same root.

### RR-diagrams-09

- **Verdict:** Revise. Round 1 added a third property. Round 2 upheld that.
- **Challenge:** round 1 Revise; round 2 Uphold, `challenge/round-2/rr-diagrams-09.md`
- **Corrected finding:** Opportunity. Every page action copies the catalog and `CollapsedKinds` in Diagrams, and the map in the Repo Explorer. The 3.0 ms and 1.1 MB per action were measured on the Repo Explorer with 4,000 types. Diagrams is not measured.
- **Fix:** Mark `DiagramCatalogResult`, `CollapsedKinds`, and `RepositoryExplorerResult` `[CloneShared]`.
- **Recurrence:** Tests that the same instances remain after a filter action, with at least one collapsed kind.

### RR-diagrams-12

- **Verdict:** Revise. Both rounds revised it. Round 2's text is used.
- **Challenge:** round 1 Revise; round 2 Revise, `challenge/round-2/rr-diagrams-12.md`
- **Corrected finding:** Opportunity. Nothing reads `DiagramKind` on the two reader interfaces, and `DiagramsOptions` repeats the `RepoExplorer:RepositoryRoot` key. Repository roots are compared under two rules: some places trim and ignore case outside Linux, others compare exact text. A difference in case alone can therefore reset the explorer or block a catalog.
- **Fix:** Delete the two interface members, and use `RepoExplorerOptions.RepositoryRootKey` in the plugin and its test. Use one comparer with the trimming rule, including for null. Share only the `tests/` folder check, because `TestProjectRule.IsTestPath` also covers project names that end in `-tests`. `IsWatching` and `DiagramWorkspace.RepositoryRoot` have test users and stay.
- **Recurrence:** Comparer tests for case and trailing separators.

### RR-delivery-02

- **Verdict:** Revise. Round 1 corrected the cause and the fix. Round 2 upheld that and named the ways to recover.
- **Challenge:** round 1 Revise; round 2 Uphold, `challenge/round-2/rr-delivery-02.md`
- **Corrected finding:** Violation. The push filter is an allow list (`workflow.yml:12-33`) that omits paths such as `.tools/**`, while the release guard exempts only `kanban/`. Merge `d99b5e4` changed only unlisted paths, so it had no CI run and could not be released. A manual merge-mode run, or a later green commit, can still be released.
- **Fix:** Replace the allow list with `paths-ignore: ['kanban/**']`.
- **Recurrence:** The filter and the guard then share the same single exemption.

### RR-delivery-05

- **Verdict:** Revise. Both rounds revised it. Round 2's text is used. The counts were checked here (see below).
- **Challenge:** round 1 Revise; round 2 Revise, `challenge/round-2/rr-delivery-05.md`
- **Corrected finding:** Opportunity. This repository keeps its own untested release pipeline, although timewarp-nuru's `master` already has a shared one (`source/timewarp-nuru-devcli/content/any/release/release-pipeline.cs:19`).
- **Fix:** Move to a `TimeWarp.Nuru.DevCli` version that contains `ReleasePipeline`, check its attestation and publishing against this repository, and replace the local release files with a call to it. Keep the pull-request handling that is specific to this repository. Checked here: the pinned 4.0.0-beta.28 does not contain the pipeline. It was added in timewarp-nuru commit `500155897` (2026-12-26), which no release tag contains yet; the newest tag is v4.0.0-beta.31. This work therefore waits for the next timewarp-nuru release.
- **Recurrence:** An integration test of the shared call.

### RR-tests-02

- **Verdict:** Revise. Both rounds revised it. Round 2's text is used.
- **Challenge:** round 1 Revise; round 2 Revise, `challenge/round-2/rr-tests-02.md`
- **Corrected finding:** Violation. After Forward, `diagrams-deep-links.browser.cs:306-307` waits for text that contains `door`, which `door-parts` also satisfies. The test passes when the URL is restored and the selection is not. The first click at line 198 has the same weakness. The Back check does not, because line 203 also checks the active entry. The related-links test uses the same helper but does not start from this state.
- **Fix:** Share one exact `ToHaveTextAsync(name)` check between both browser tests. Keep the timeout, the visibility check, and the overlapping names.
- **Recurrence:** The shared helper.

### RR-x-01

- **Verdict:** Revise. Round 1 rejected the shared choice. Round 2 upheld that.
- **Challenge:** round 1 Revise; round 2 Uphold, `challenge/round-2/rr-x-01.md`
- **Corrected finding:** Opportunity. The two plugins choose repositories separately, as `diagrams-options.cs:6-9` intends. When they differ, the links between them disappear without a reason, `/diagrams` can start a map load that it then discards, and an open Diagrams tab can keep old links.
- **Fix:** Keep the choices separate. Name the other plugin's repository when they differ, compare the roots before loading the map, and check the links again when either repository changes.
- **Recurrence:** Tests of the two repositories differing and matching again, including in an open tab.

## Disagreements between the challengers

| ID | Round 1 | Round 2 | Settled by |
|----|---------|---------|------------|
| RR-diagrams-03 | "Commit the requested root only after success, or Reload keeps using a path that failed." | "The proposed success-only commitment contradicts that enforced contract." | Round 2, read here. `MissingPath_Should_BeAMessageAndStayChosen` in `repository-explorer.open.cs` requires a failed path to stay chosen for Reload |
| RR-delivery-05 | "The count is 14." | "thirteen repositories defining `CheckTagPinAsync` under `tools/dev-cli`" | Both are right, checked here by search: 13 local copies, this repository's included, plus the shared one in timewarp-nuru. The original "twelve" is wrong |
| RR-delivery-05 | "move the release steps into `TimeWarp.Nuru.DevCli`" | "an existing shared implementation in Nuru master" | Round 2, read here. The move has already been made in timewarp-nuru, but it is not released yet |
| RR-diagrams-08 | "cache one loader result per root" | "Caching the disposable result by root alone risks reuse after disposal or stale results." | Round 2. The shared load needs an owner |

## Notes for recommendations

- **Order:** RR-diagrams-03 and RR-diagrams-02 both change how a finished load reaches the page, so plan them together, with
  RR-diagrams-01 and RR-diagrams-05 next to them. RR-delivery-05 waits for a timewarp-nuru release and comes before
  RR-delivery-08. RR-explorer-ui-10 comes before
  RR-explorer-ui-15. RR-x-02 comes before the matching sentence in RR-delivery-12.
- **Synthesis groups:** group A no longer means one shared type for both plugins. It means one completion event per plugin
  (RR-diagrams-03) and one shared owner of the load (RR-diagrams-08).
- **Measure first:** RR-shell-01 (asset requests), RR-explorer-core-06, RR-explorer-ui-11 (virtualizing only), RR-state-09, and
  RR-state-10.
- **Other repositories:** RR-x-02 is work in timewarp-state, and part of RR-state-10 is in the package that exports spans.

Status: complete
