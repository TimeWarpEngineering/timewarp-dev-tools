# Recommendations

- Written by: claude-opus-5-6 / 9c7d3f6c-1732-46bc-ae6b-22e2e2d3b7c6, 2026-12-26
- Input: the 62 `Accept` and 14 `Revise` rows in `disposition.md`. Fix details come from the boundary files and
  `synthesis.md`; for a `Revise` row, `disposition.md` replaces them.
- Snapshot: reviewed revision `6fb4871b2`. The source checkout has no change outside `kanban/` since then.

This list is a proposal. No task has been filed, and this step ran no build or test.

## Summary

There are 34 tasks: 32 in this repository, T3 mostly in timewarp-ganda, and T4 in timewarp-state. Together they cover all
76 open findings, and each finding belongs to one task.

- **Start with T1, T2, and T5.** T1 stops merges that cannot be released and builds packages with the released .NET 11 SDK. T2
  removes a known cause of red CI. T5 makes a timewarp-ganda page reachable that the shell refuses today.
- **Then fix the wrong information on screen:** T7 to T9 for the State inspector, T14 for type links, and T17 to T19 for open
  repositories and live reload.
- **Only T30 waits on something outside this list:** the next timewarp-nuru release.

## How sure the findings are

- **Not double-checked:** 0 findings (IDs: none).
- **Correction not confirmed:** 0 findings (IDs: none).
- Models other than the one that raised the findings challenged all of them.
- Round 2 wrote the final text of six findings, and the review allows no third round. Nobody has challenged that final wording,
  so read the code again before starting: RR-diagrams-02 (T18), RR-diagrams-03 (T17), RR-diagrams-08 (T21), RR-diagrams-12 (T16),
  RR-delivery-05 (T30), and RR-tests-02 (T2).
- **Coverage is partial.** All seven boundaries were reviewed. The images were skipped, and the five CI repair prompts and 44
  fixture files were only sampled. See `coverage.md`.

## Tasks

The order respects every dependency. "Depends on" lists only what must land first. Each task includes the tests named in its
findings' Recurrence lines.

### Releases, CI, and other repositories

| # | Task | Depends on | Findings |
|---|------|------------|----------|
| T1 | Run CI for every merge except `kanban/`, and use the released .NET 11 SDK | - | RR-delivery-01, RR-delivery-02 |
| T2 | Fix the browser tests' waits and the Forward check, using helpers in a new shared test project | - | RR-tests-01, RR-tests-02 |
| T3 | In timewarp-ganda: keep CI repair prompts out of worktrees. Here: delete the six leftover files | - | RR-delivery-07 |
| T4 | In timewarp-state: delete the older State inspector and its two packages | - | RR-x-02 |

### Shell and plugin contract

| # | Task | Depends on | Findings |
|---|------|------------|----------|
| T5 | Open plugin links whose last segment contains a dot | - | RR-shell-01 |
| T6 | Clear a plugin's error panel on navigation, and tidy the shell and its contract | - | RR-shell-02, RR-shell-03, RR-shell-04, RR-shell-05, RR-shell-06, RR-shell-07 |

### State inspector

| # | Task | Depends on | Findings |
|---|------|------------|----------|
| T7 | Delete the inspector's unused code, and add a render test with recorded actions | - | RR-state-11, RR-tests-04 |
| T8 | Keep one record per store in the inspector log, and read the log once per render | T7 | RR-state-02, RR-state-03, RR-state-04, RR-state-05, RR-state-08 |
| T9 | Correct the Diff tab's "no change" message, the selected tab for screen readers, and out-of-range times | T8 | RR-state-06, RR-state-07, RR-state-14 |
| T10 | Replace the inspector's string choices with types, and make the log row a record | T8 | RR-state-12 |
| T11 | Handle a batch of spans as one change | T8 | RR-state-09 |
| T12 | Show when a span batch is refused for its size | - | RR-state-10 |
| T13 | Correct the theme colors in the inspector and the Repo Explorer tree | - | RR-state-01, RR-state-13, RR-explorer-ui-08 |

### Repository map

| # | Task | Depends on | Findings |
|---|------|------------|----------|
| T14 | List the right types and projects in the map, and give each one a link that opens it | - | RR-explorer-core-01, RR-explorer-core-02, RR-explorer-core-04 |
| T15 | Store the test-project result on the project map, and remove the repeated node lookup | T14 | RR-explorer-core-07, RR-explorer-core-08 |

### Open repository and live reload

| # | Task | Depends on | Findings |
|---|------|------------|----------|
| T16 | Compare repository roots in one place, and delete unused Diagrams contract members | - | RR-diagrams-12 |
| T17 | Tell every tab when a repository load ends, in both plugins | T16 | RR-diagrams-03, RR-explorer-core-05, RR-explorer-ui-06 |
| T18 | Make live reload follow folder renames, ignore files outside the solution, and report a failed watcher | T17 | RR-diagrams-01, RR-diagrams-02, RR-diagrams-05 |
| T19 | Keep a diagram open when its model is renamed | T17 | RR-diagrams-04 |
| T20 | Make Browse work during a load, and report a folder that cannot be read | - | RR-explorer-ui-02, RR-explorer-core-03 |
| T21 | Load a solution once for both plugins, and share the folder browser | T17, T18, T20 | RR-diagrams-08 |
| T22 | Say when the two plugins show different repositories, and refresh their links | T17 | RR-x-01 |

### Diagrams and page behavior

| # | Task | Depends on | Findings |
|---|------|------------|----------|
| T23 | Let a diagram reader name the files it depends on, and contain a reader that throws | T18 | RR-diagrams-07, RR-diagrams-11 |
| T24 | Highlight the right participant box and the right source line | - | RR-diagrams-06, RR-diagrams-10 |
| T25 | Stop losing letters in the four filter boxes | - | RR-explorer-ui-01 |
| T26 | Fix keyboard focus and jump behavior in the Repo Explorer | - | RR-explorer-ui-03, RR-explorer-ui-04, RR-explorer-ui-07, RR-explorer-ui-13 |
| T27 | Stop copying the map and catalog on every action, and look up the selected type once | - | RR-diagrams-09, RR-explorer-ui-11 |
| T28 | Show a loading line on the first visit instead of a blank page | - | RR-explorer-ui-10 |
| T29 | Store the Repo Explorer's current pane as one value, with a component for each pane | T15, T26, T27 | RR-explorer-ui-12, RR-explorer-ui-14 |

### Tooling, tests, and documentation

| # | Task | Depends on | Findings |
|---|------|------------|----------|
| T30 | Replace the local release code with the shared timewarp-nuru pipeline, then make dev CLI warnings errors | T1, and a timewarp-nuru release that contains `ReleasePipeline` | RR-delivery-05, RR-delivery-08, RR-delivery-10 |
| T31 | Fix the package settings and the dev CLI's clean and sample commands | - | RR-delivery-03, RR-delivery-04, RR-delivery-06, RR-delivery-09, RR-delivery-11 |
| T32 | Move the remaining copied test setup into the shared test project, and check dependency rules in one test | T2 | RR-tests-03, RR-tests-05, RR-tests-06 |
| T33 | Measure the map scan, and run it in parallel if that saves enough time | T14, T15 | RR-explorer-core-06 |
| T34 | Correct the outdated documentation and source comments | T4, T28 | RR-delivery-12, RR-diagrams-13, RR-explorer-core-09, RR-explorer-ui-15 |

## Notes for each task

Only what the title and the findings do not make obvious.

- **T1:** Replace the `paths` list with `paths-ignore: ['kanban/**']`. Also remove the preview message setting from
  `tests/Directory.Build.props`. ganda's baseline template has the same preview line, so correct it there as well, or an audit
  can bring it back.
- **T2:** `repo-explorer-jump.browser.cs` already has the right wait. The new project holds only the browser helpers at first, and
  T32 adds the rest.
- **T3:** A walk writes the prompt into the worktree, and the next broad commit adds it. Deleting the files here without the ganda
  change does not last.
- **T4:** The fixes in T8 and T9 are then needed only here. Before deleting, repeat the search for projects that reference the
  two packages.
- **T5:** First remove `:nonfile` in a test host and request `_framework/blazor.web.js`, one `_content` file, and `/probe/a.b`. If a
  missing asset then reaches the page, keep the constraint and have `Link` refuse the path. The four texts that describe
  `:nonfile` are listed under RR-shell-01 in `synthesis.md`.
- **T6:** Two contract changes break callers on purpose: an unknown icon name throws at registration, and `RelatedLinkRequest`
  becomes a closed set of types. timewarp-ganda uses the icon name `Inbox`, which does not exist, so it must change that name
  when it takes the new version.
- **T8:** Record each store's first sequence when its first span arrives. The snapshot index, the pause buffer, and the previous
  snapshot need the same record, which is why these five findings are one task.
- **T9:** Write `"true"` or `"false"` for `aria-selected`. Arrow keys and tab panels are not part of it.
- **T11:** The repeated work is in the code, but nobody has measured whether it is noticeable. Time one large batch first.
- **T12:** First check whether any org app sends a batch over 1 MiB. If none does, only add the refused count to the toolbar. If one
  does, splitting batches is a change to the export package in timewarp-state.
- **T13:** Follow the shell: light by default, dark by attribute. Add one contrast test over all the color tokens.
- **T14:** The first of two types with the same name keeps its link, so no working link changes. Links to multi-targeted projects do
  change, because the framework leaves the name.
- **T16:** Keep `IsWatching` and `DiagramWorkspace.RepositoryRoot`, which tests use.
- **T17:** After a success, idle tabs show the new repository. After a failure, they keep their view and mark it as out of date.
  Keep the tested rule that a failed path stays chosen for Reload. A waiting tab moves on when a newer load starts, and the old
  load still finishes, so that it still enters the recent list.
- **T18:** A watcher failure must publish a catalog with a higher version, because the page ignores any other. Setting the message
  alone does nothing.
- **T19:** Change only what happens when a new catalog arrives. A wrong URL that the user opened must still clear the selection.
- **T21:** The shared load needs one owner that disposes of it and drops it on Open or Reload. A cache keyed only by path is not
  safe. Each plugin keeps its own choice of repository.
- **T23:** Cancellation must pass through the new error handling.
- **T25:** Use `@bind:get`, `@bind:set`, and `@bind:event="oninput"` in all four boxes. They are in three plugins.
- **T27:** Mark `DiagramCatalogResult`, `CollapsedKinds`, and `RepositoryExplorerResult` `[CloneShared]`. Limit how many types the
  pane draws only if a timed keystroke is still slow afterwards.
- **T29:** This is a refactoring with no known fault behind it. It comes after the page fixes so that they are not written twice.
- **T30:** On 2026-12-26 the newest timewarp-nuru tag was v4.0.0-beta.31, and it does not contain the pipeline. Check attestation and
  publishing against this repository before deleting the local files, and keep its pull request steps. RR-delivery-10 also
  belongs in ganda's workflow template.
- **T31:** `ganda repo audit` requires a `verify-samples` command. Until the audit makes an exception for repositories without
  samples, print "No samples in this repository" instead of deleting it. Confirm on one pack that source links work.
- **T32:** Write the dependency rules as a small table in the test. Ramani's `PackageConformance` would add a domain package, which rule
  I4 in `architecture.md` forbids.
- **T33:** If the measured gain is small, close the task without a code change.
- **T34:** Each other task corrects the documents it makes wrong. This one covers only text that is already out of date.

## Checks to add in other repositories

These would stop a fault from returning across the org. They are part of the tasks shown.

| Check | Where | With |
|-------|-------|------|
| Reject `dotnet-quality: preview` once the requested .NET version is released | `ganda repo audit` | T1 |
| The CI push filter excludes only what the release guard exempts | `ganda repo audit` | T1 |
| Refuse `value=` together with `@oninput` on an input | A Razor analyzer or `ganda repo audit` | T25 |
| Refuse assigning an awaited value directly to a state property | A TimeWarp.State analyzer | T20 |

## Questions for the owner

None. Every finding has a verdict that needs no owner decision.

Status: complete
