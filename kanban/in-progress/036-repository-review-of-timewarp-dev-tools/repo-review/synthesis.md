# Synthesis

- Written by: claude-opus-5-6 / 1962de01-292c-410b-a259-6c619932ba99, 2026-12-23
- Input: the seven files in `boundaries/`, `findings.md`, and `architecture.md`
- Snapshot: reviewed revision in `scope.md`. The source checkout has moved to `7aec165f`, and only files under `kanban/`
  changed since.
- Independence: the same model wrote every boundary file, in other sessions. Agreement between them is not
  independent confirmation.

`P` is `source/timewarp-dev-tools`. No build, test, or audit was run, and no page was opened. Everything below that is marked
"read here" was checked in the source during this step. The other claims are the boundary reviewers' and were not
checked again.

## Result

| | Violation | Opportunity | Total |
|---|---|---|---|
| Boundary findings | 35 | 41 | 76 |
| Merged into another finding | 1 | 1 | 2 |
| New, cross-boundary | 0 | 2 | 2 |
| Open for challenge | 34 | 42 | 76 |

One of the 34 Violations, RR-state-14, has a constructed trigger.

The most important results:

- **The project structure is sound.** No observed dependency breaks an intended rule, and there are no cycles.
- **Most behavior faults are in shared state**, in three places: which repository is open, what "Live" means, and what the
  State inspector's log remembers. Groups A to C below cover 12 open findings.
- **Two delivery faults can hold back or skip a release** (RR-delivery-02, RR-tests-01), and one means packages are still built
  with a .NET release candidate (RR-delivery-01).
- **One contract fault already blocks an org page:** timewarp-ganda's board for `timewarp.enterprises` (RR-shell-01).

## Merged findings

| Merged | Into | Why |
|--------|------|-----|
| RR-explorer-ui-05 | RR-diagrams-03 | The same fault in the other plugin: a new load in one tab is not announced to the others |
| RR-explorer-ui-09 | RR-diagrams-09 | The same missing attribute in the other plugin: every action copies the loaded data |

Each surviving finding covers both plugins, and the evidence in both boundary files carries over.

## New findings

### RR-x-01

**Opportunity.** Repo Explorer and Diagrams each remember their own open repository, and their links to each other disappear
without a message when the two differ.

- **Location:** `P-diagrams/catalog/diagram-workspace.cs:37,107-114`; `P-repo-explorer/repository-explorer.cs:53,124-131`;
  `P-diagrams/features/diagrams/diagrams-state.load-type-map.cs:38-39`;
  `P-diagrams/diagrams-related-link-contributor.cs:64-67`; `P-diagrams/components/pages/DiagramsPage.razor:79,405`
- **Intent:** `diagrams-options.cs:6-10` says that both plugins start on the same repository, that the page can choose another
  one, and that Diagrams keeps its choice to itself. It does not say what should happen to the links between them.
- **Trigger (produced):** in a host with both plugins, such as timewarp-architecture's, open another repository on one of
  the two pages.
- **Impact:**
  - "Open in Repo Explorer" is missing in Diagrams, and the "Diagrams" links are missing in the Repo Explorer. Neither page
    says why.
  - The other page still shows the first repository, so the user has to choose the repository twice.
  - Opening `/diagrams` still loads the Repo Explorer's map of the first repository, only to discard it. Task 024 measured
    that load at 31 seconds for timewarp-architecture.
  - The Diagrams page reads the map once, on its first interactive render. If the Repo Explorer reloads or changes
    repository in another tab, an open Diagrams page keeps the old map.
- **Evidence:** read here, not run.
- **Fix:** keep the chosen repository, its load, and one "changed" event in a single type under `P-repo-explorer/loading/`, and
  have both plugins use it. This is the same type that RR-diagrams-08 and RR-diagrams-03 need. If the choices should stay
  separate, compare the roots before loading the map, and show a line that names the other plugin's repository.
- **Decision needed:** one shared choice, or two. Sharing is recommended.
- **Recurrence:** the single owner, plus a test that opens a repository in one plugin and checks a link in the other.

### RR-x-02

**Opportunity.** The State inspector still exists in two repositories, and the older copy has the same faults.

- **Location:** `P-state/inspector-log.cs`, `P-state/features/inspector/inspector-view.cs`, and
  `P-state/components/inspector/`; the older copies are in timewarp-state, `source/timewarp-state-devtools/`, at `3c65f84e`
- **Evidence (read here):** `inspector-log.cs`, `store-selection.cs`, `inspector-view.cs`, `DiffPanel.razor`, and
  `TabStrip.razor` differ between the two repositories only in their namespace line. RR-state-02 to RR-state-08 therefore
  exist in both.
- **Trigger (produced):** any fix to the inspector here. The older packages still ship with each timewarp-state release.
- **Impact:** every fix is needed twice, or the older packages keep the faults.
- **Why it can go now:** the older packages' readme keeps them until `TimeWarp.DevTools.State` is published and the
  timewarp-architecture host uses it. Both have happened. No `.csproj`, `.props`, or `.cs` file in the org's `master`
  checkouts, outside timewarp-state, references `TimeWarp.State.DevTools.App` or `.Hosting`. Only two ganda tests mention the
  name, as sample paths. No open timewarp-state task for the deletion was found.
- **Fix:** delete the older inspector and its two packages in timewarp-state instead of fixing it there. Then correct the
  passage in RR-delivery-12 that says they stay.
- **Recurrence:** none needed once one copy remains.

## Findings that apply more widely

Each of these keeps its ID. The added part was read here, and a challenger should check it with the rest.

### RR-diagrams-03

Now covers both plugins (takes in RR-explorer-ui-05).

- **Claim:** opening or reloading a repository in one tab leaves other tabs on the old one, and their Reload then switches
  repository.
- **Added trigger:** a failed Open does the same. The first tab opens a mistyped path. The second tab keeps its repository
  until the user presses Reload, and then shows "does not exist" for a path that user never typed.
- **Conflict in the source:** `diagrams-state.cs:8-9` says every tab sees the same choice, while `refresh-catalog.cs:6` says a late
  event never replaces the catalog with another repository's. Both cannot hold, so the fix has to change one of them.
- **Fix:** announce the end of every load and let idle tabs adopt it. A failed load should probably not replace what other
  tabs show; the challenger should test that point.

### RR-diagrams-09

Now covers both plugins (takes in RR-explorer-ui-09).

- **Claim:** every page action copies the whole catalog, and in the Repo Explorer the whole map.
- **Measured:** 3.0 ms and 1.1 MB per action for 4,000 types. That measurement is from RR-explorer-ui-09, on the Repo Explorer.
- **Fix:** mark `RepoExplorerState.RepositoryExplorerResult` and `DiagramsState.DiagramCatalogResult` `[CloneShared]`. Only
  `DiagramsState.RepositoryMap` has it today (`diagrams-state.cs:60`).

### RR-explorer-core-02

Diagrams is affected too. `DiagramTypeLink.Href` builds its link from the same slug (`diagram-type-link.cs:38-42`). Diagrams can
pick the right one of two types with the same full name, and the link still opens the other one. That file's Design region says
the page "never guesses between namesakes". Fixing the slug fixes both.

### RR-explorer-ui-01

Four inputs have the fault, not two. The other two are the Diagrams filter (`DiagramsPage.razor:330`) and the State inspector's
filter (`InspectorToolbar.razor:19-22`). The other text inputs in the source, the jump box and the two path boxes, use `@bind`.

### RR-explorer-ui-06

The second half also applies to Diagrams: `DiagramsPage.razor:125-130` goes back to `/diagrams` after an Open even when the Open
failed, so the user loses the link they were on. Diagrams does not clear its filter, so the first half does not apply.

### RR-explorer-ui-10

`/diagrams` has the same blank first page. `DiagramsPage.razor:51-57` waits for the whole load while prerendering. Once
interactive, that page also shows no progress, only "Loading the repository...". Fixing this makes the prerender item of
RR-explorer-ui-15 true again.

### RR-explorer-core-05

`DiagramWorkspace.LatestAsync` waits in the same way (`diagram-workspace.cs:116-138`), and its load cannot be cancelled either
(`:212`). RR-diagrams-08 mentions this too. It is tracked here only.

### RR-diagrams-08

- **Wider:** the second load can start from either page. The Diagrams page starts the Repo Explorer's load, and a Repo Explorer
  type pane starts the Diagrams load through the related-link contributor (`diagrams-related-link-contributor.cs:50`).
- **Narrower:** only the folder browser is the same in both pages. The Repo Explorer's chooser also has a recent list and a popover.

### RR-diagrams-12

Two more places compare repository roots by hand: `repo-explorer-state.cs:164` and `RepoExplorerPage.razor:336`. Both compare
exact text, while `RepositoryExplorer` ignores case outside Linux. Also, `DiagramEntry.IsTestPath` (`diagram-entry.cs:58-62`)
repeats the folder rule in `TestProjectRule.IsTestPath`.

### RR-shell-01

If `:nonfile` is removed, four texts that describe it must change too: the comment at `DevToolsPage.razor:6-8`, the Design regions at
`node-route.cs:14-15` and `diagram-route.cs:13-14`, and `documentation/writing-a-plugin.md:110-111`.

### RR-shell-03

`documentation/writing-a-plugin.md:72` describes the icon fallback and must change with the fix.

### RR-delivery-01

The fix also touches `tests/Directory.Build.props`, which sets the same `SuppressNETCoreSdkPreviewMessage`.

## Disagreements settled in the code

| Question | Answer |
|----------|--------|
| `explorer-core` dropped "a failed Open replaces the shown map for every tab" as intended. `explorer-ui` says other tabs are not told | Other tabs are not told. `repo-explorer-state.refresh-load-status.cs:28` ignores the event on a page that is not loading. The failed path replaces only the shared choice, which other tabs meet on their next Reload. The test that `explorer-core` cited checks the shared object, not a page |
| `explorer-ui` says RR-explorer-ui-13 belongs in a chooser shared with Diagrams | It does not. Diagrams has no popover (`DiagramsPage.razor:237-286`). The focus fix stays in the Repo Explorer; only the folder browser should be shared |
| `shell` found no source that asks for a Purpose region in Razor files | The `tw-agent-context-regions` skill gives a Razor form for it. That is guidance, not an enforced rule, so it is still an evidence gap (below) |
| `inventory.md` names `AddStatePlugin` | The method is `AddState` (RR-shell-07). The inventory is frozen, so it is corrected here |

## Evidence gaps

These are not findings. The three gaps in `architecture.md` also stand.

- **Must a Razor file have a Purpose region?** All 9 Razor components in Repo Explorer and Diagrams have one. None of the 11 in the
  shell or the 13 in State does (`_Imports.razor` not counted). No check asks for it. If it is a rule, it belongs in an
  analyzer or a `ganda repo audit` check.

## Root causes

Findings are grouped where one change or one decision covers several. Each finding keeps its own verdict. A finding may be in
more than one group.

| Group | Root cause | Findings | One change that helps all |
|-------|------------|----------|---------------------------|
| A. Open repository | Two singletons own the same facts, and neither announces a finished load | RR-diagrams-03, RR-diagrams-08, RR-x-01, RR-explorer-core-05 | One shared type for the choice, the load, and the event |
| B. "Live" label | "Live" is shown whenever there is no error message, so a missed failure looks healthy | RR-diagrams-01, 02, 03, 05, 07 | An explicit live status, set by the watcher. RR-diagrams-01, 05, and 07 also need their own fixes |
| C. Inspector log | Facts about each store are worked out from rows that get trimmed | RR-state-02, 03, 04, 05 | One record per store, written when a span arrives |
| D. Links | A link can be built that does not open its target | RR-shell-01, RR-explorer-core-02, RR-explorer-core-04, RR-diagrams-04 | None. A round-trip test for every link builder would catch each |
| E. Copied data | Large immutable results are cloned on every action | RR-diagrams-09, then RR-explorer-ui-11 | `[CloneShared]`, first |
| F. Theme colors | Each plugin defines its own colors, and nothing checks them | RR-state-01, RR-state-13, RR-explorer-ui-08 | The shell's light-by-default pattern and one contrast test |
| G. Copied tests | A test fix reaches one copy | RR-tests-01, 02, 03 | A shared test support project |
| H. Copied delivery code | Files shared by hand across org repositories | RR-delivery-01, 04, 05, 07, 10 | Changes in timewarp-ganda or timewarp-nuru, as well as here |
| I. Documentation drift | Text not updated with the code | RR-shell-07, RR-explorer-core-09, RR-diagrams-13, RR-explorer-ui-15, RR-delivery-12 | One documentation pass, after the behavior fixes |

Group A should be decided before RR-diagrams-03 is fixed. Otherwise that fix is written twice and then replaced.

**Known before this review:** RR-tests-01, RR-explorer-ui-01, RR-explorer-ui-02, and RR-explorer-ui-10 were each written down in a
finished task's notes and never became a task. This repository has no other open task today.

**Missing tests:** most of these faults have no test. Each boundary finding names the test in its Recurrence line, and that test
belongs in the same change as the fix.

## Ranking: Violations

By impact: broken contracts and releases first, then wrong results, then display and small faults.

| Rank | ID | Finding | Why here |
|------|----|---------|----------|
| 1 | RR-shell-01 | Links ending in a dotted name are refused | An org page cannot be opened, and the fault is in the published contract |
| 2 | RR-delivery-02 | A merge outside the path list starts no CI, so the release is refused | Version beta.7 was never published |
| 3 | RR-tests-01 | Browser tests wait for a load that may not come | Turns `master` red, which also holds a release |
| 4 | RR-delivery-01 | CI builds with a .NET 11 release candidate | Affects every published package |
| 5 | RR-diagrams-03 | Other tabs keep the old repository | Reload then opens a repository the user did not choose |
| 6 | RR-explorer-core-02 | Of two types with the same name, one cannot be opened | Shows the wrong type, with no warning |
| 7 | RR-state-02 | "Follow live" switches stores on every span | The State panel is unusable once the log is full |
| 8 | RR-state-04 | The State panel is out of date after Resume | Shows a wrong value as current |
| 9 | RR-state-05 | The Diff tab denies an earlier snapshot | Shows a wrong diff |
| 10 | RR-state-06 | "No change" is reported as a configuration mistake | Sends the user after a problem that does not exist |
| 11 | RR-diagrams-02 | A failed watcher still says "Live" | Hides that updates have stopped |
| 12 | RR-diagrams-01 | A renamed folder is missed, then listed twice | Confirmed by a run |
| 13 | RR-diagrams-05 | Live reload adds models outside the solution | The list depends on what was saved |
| 14 | RR-diagrams-04 | Renaming an open model hides its diagram | Happens during normal editing |
| 15 | RR-state-03 | The snapshot index keeps growing | Memory grows until Clear |
| 16 | RR-explorer-core-04 | Multi-targeted projects have the framework in their name and link | Affects two org repositories |
| 17 | RR-explorer-core-01 | `extension` blocks are listed as types | Confirmed by a run; wrong counts in three org repositories |
| 18 | RR-explorer-ui-01 | Fast typing in four filters can lose letters | Seen in the jump box before its fix |
| 19 | RR-explorer-ui-02 | Browse can do nothing during a load | Fails without a message |
| 20 | RR-shell-02 | An error panel stays after navigation | Hides a page that works |
| 21 | RR-explorer-ui-06 | A failed load clears the filter, the open nodes, or the link | Loses the user's place |
| 22 | RR-state-01 | The inspector stays dark in the Light theme | Affects every user with a dark OS who picks Light |
| 23 | RR-explorer-ui-08 | Verb colors are hard to read | Below WCAG AA in most cases |
| 24 | RR-state-07 | The selected tab is not exposed | Screen reader users only |
| 25 | RR-explorer-ui-04 | Jumping to the current node does nothing visible | Looks like a failed search |
| 26 | RR-explorer-ui-07 | `/` leaves the open jump box | Needs a chip click first |
| 27 | RR-explorer-ui-03 | Focus can stop one row short | Short timing window |
| 28 | RR-diagrams-06 | The lifeline is highlighted, not the box | Sequence diagrams only |
| 29 | RR-explorer-core-03 | An unreadable folder looks empty | Missing message |
| 30 | RR-delivery-03 | `dev build --clean` cleans the wrong output | A developer option |
| 31 | RR-tests-02 | The Forward check cannot fail | A gap in one test |
| 32 | RR-state-08 | One render can mix log versions | Corrected by the next render |
| 33 | RR-delivery-04 | `verify-samples` checks nothing | Nothing calls it |
| 34 | RR-state-14 | An out-of-range start time answers 500 | Constructed trigger |

## Ranking: Opportunities

By how much code or risk the change removes.

| Rank | ID | Finding |
|------|----|---------|
| 1 | RR-diagrams-08 | Diagrams repeats the Repo Explorer's load and folder browser |
| 2 | RR-x-01 | The two plugins remember separate repositories |
| 3 | RR-delivery-05 | The release pipeline is copied into twelve repositories |
| 4 | RR-tests-03 | About 2,400 lines of test setup are copies |
| 5 | RR-x-02 | The State inspector exists in two repositories |
| 6 | RR-diagrams-09 | Every page action copies the catalog or the map |
| 7 | RR-explorer-ui-10 | The first visit is blank until the load ends |
| 8 | RR-diagrams-07 | A reader cannot name the other files it depends on |
| 9 | RR-diagrams-11 | One reader that throws stops the whole load |
| 10 | RR-explorer-ui-12 | Which pane is shown is spread over four members |
| 11 | RR-tests-04 | No test renders the inspector with data |
| 12 | RR-tests-05 | Dependency rules are checked only in part |
| 13 | RR-explorer-core-05 | A replaced load runs to the end and others wait for it |
| 14 | RR-explorer-ui-11 | A project's pane draws every type on each action |
| 15 | RR-explorer-core-06 | Projects are scanned one at a time |
| 16 | RR-state-09 | Work repeats for every span in a batch |
| 17 | RR-state-10 | A large span batch is refused without a sign |
| 18 | RR-state-12 | Closed choices are strings |
| 19 | RR-explorer-core-07 | The test-project fact is kept beside the map |
| 20 | RR-state-11 | Unused inspector code |
| 21 | RR-explorer-core-08 | A repeated lookup and unused members |
| 22 | RR-shell-04 | `RelatedLinkRequest` holds two shapes |
| 23 | RR-shell-03 | An unknown icon name is replaced silently |
| 24 | RR-delivery-09 | Packages carry no debug symbols |
| 25 | RR-delivery-08 | The dev CLI compiles with 65 warnings |
| 26 | RR-delivery-10 | The break-glass condition is written four times |
| 27 | RR-diagrams-10 | The source pane ignores a diagnostic's file |
| 28 | RR-diagrams-12 | Unused contract members and repeated facts |
| 29 | RR-explorer-ui-13 | The popover does not manage focus |
| 30 | RR-explorer-ui-14 | Repeated actions and helpers |
| 31 | RR-delivery-07 | Six leftover CI repair files at the root |
| 32 | RR-delivery-06 | A props file that does nothing |
| 33 | RR-delivery-11 | A package reference hidden in the version file |
| 34 | RR-state-13 | Hint text has low contrast |
| 35 | RR-tests-06 | Four small test leftovers |
| 36 | RR-shell-05 | An unused cascading value |
| 37 | RR-shell-06 | Two identical imports files |
| 38 | RR-delivery-12 | Documentation drift: guide, readme, and dev CLI comments |
| 39 | RR-diagrams-13 | Documentation drift: Diagrams |
| 40 | RR-explorer-core-09 | Documentation drift: Repo Explorer core |
| 41 | RR-explorer-ui-15 | Documentation drift: Repo Explorer page |
| 42 | RR-shell-07 | Documentation drift: `AddStatePlugin` |

## For the challenger

- **Scope of round 1:** the 76 open findings. The two merged ones are covered through the findings they merged into.
- **Read both parts.** For an ID under "Findings that apply more widely", challenge the boundary file's claim together with the
  text here.
- **Independence:** `claude-opus-5-6` raised every finding, so a different model is preferred. A new session of the same model counts
  as degraded independence.
- **Most in need of a check**, because the claim depends on framework behavior or timing that was read and not run: RR-shell-01 (does
  removing `:nonfile` keep the asset routes?), RR-explorer-ui-01, RR-explorer-ui-02, RR-explorer-ui-03, and RR-diagrams-02.
- **Remedies to test:** the shared type of group A, and whether idle tabs should adopt a failed load.

Status: complete
