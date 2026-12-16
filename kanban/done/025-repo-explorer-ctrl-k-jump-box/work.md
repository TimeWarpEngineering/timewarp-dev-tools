# Task 025 work

## Goal (implementer restatement)

Add a keyboard jump box to the Repo Explorer, so a type, route, slice or project can be found by
name without knowing where it lives:

- `Ctrl+K` (and `Cmd+K` on a Mac) opens a modal search box from anywhere on the Repo Explorer
  page while a map is on screen. `Escape` closes it, and focus goes back to the element that had
  it before the box opened.
- Typing searches every type, route, slice and project of the map. Results rank by match class:
  exact name, then prefix, then substring, then capital initials (`CRH` finds
  `CreateRoleHandler`). Inside one class, ties break by the project's order in the map, then by
  name.
- Scope chips (Types, Routes, Slices, Projects) each show how many matches that kind has and
  turn the kind on or off in the list.
- The result list is capped (a fixed number of rows) and says how many matched in total.
- The highlighted result shows its facts: kind, `project › slice`, and `path:line`.
  Up/Down move the highlight, Enter opens it: it becomes the tree selection and the URL (the
  existing deep link from tasks 020/021), with a history entry, so Back returns to the previous
  pane.
- Typing stays responsive on `timewarp-architecture` (about 3,900 types); the box works with the
  keyboard alone and in the light and dark themes.
- No version bump and no release.

Acceptance: Ctrl+K and Cmd+K open, Escape closes and restores focus; the four rank classes order
as above on `timewarp-architecture`, with a measurement in `## Results`; chips filter and count;
the cap and total show; Enter selects and navigates, Back returns; bUnit tests for ranking and
scopes and a Playwright test for open, search, Enter and Back; screenshots in both themes;
`./bin/dev build` green and the touched runfiles pass.

## Results

The Repo Explorer has a jump box. `Ctrl+K` (or `Cmd+K`) anywhere on the page, or the new **Jump to…** button in the repository bar, opens a modal search over every type, route, slice and project of the map (test projects included). `JumpIndex` (map/jump-index.cs) builds one flat list of entries per map and ranks each search by match class: exact name, then prefix, then substring, then capital initials (`CRH` finds `CreateRole.Handler`, matching ignores case). Ties break by the project's order in the map, then by name. A type matches on its short name, a route on its template and its `VERB template` label, a slice on its label, a project on its name. Scope chips (Types, Routes, Slices, Projects) show every kind's match count and turn a kind on or off; the list shows the first 50 hits and says "First 50 of N matches". Up/Down move the highlight, whose kind, full name, project › slice, `path:line` and match class show beside the list; the full name and path wrap only after a `.` or `/` (a `<wbr>`), never inside a name. Enter (or a click) dispatches the existing `NavigateToNode` action with the hit's deep link, so the page's `FollowRoute` selects the node, opens the tree to it and scrolls it into view, and Back and Forward work as for any link. Escape (or a click on the backdrop) closes the box and `repo-explorer-jump.js` puts focus back on the element that had it. The box is an `aria-modal` dialog with a combobox and listbox (`aria-activedescendant`), Tab wraps inside it, and every colour is a `--devtools-*` token, so it follows both themes. The box's open state, query, scopes and highlight are component-local (presentational panel state); opening a result is the action. The query input is `@bind` with `@bind:event="oninput"`, so typing ahead of the server never loses a letter. Fix pass 3 also fixes two sidebar-tree focus races from task 023 that made CI red, on master too: an echoed focus event no longer takes `ActiveRowKey` back, and a pending focus waits for a render built after the key. No version bump, no release.

### Measurement (timewarp-architecture master, Release host, 1886 x 1030, headless Chromium)

Map: 55 projects, 3,882 types, 94 routes (load 35.9 s). Latency is the time from the keydown to the box's render for that key landing in the DOM (the box's `data-query` / `data-active` attribute), over the Blazor Server circuit, three runs:

| What | Result |
|---|---|
| Ctrl+K to the query focused | 63 ms first open (builds the index), 13-22 ms after |
| Type `CreateRoleHandler` one key at a time (17 keys) | median 14.5-14.8 ms, max 15.5-16.3 ms |
| Type `e` (3,972 matches, all ranked, first 50 drawn) | 14.4-15.5 ms |
| Type `State` (565 matches) | median 12.6-13.4 ms, max 13.9-15.8 ms |
| ArrowDown x 20 | median 14.4-15.0 ms, max 15.7-16.3 ms |
| Enter on `CRH` to the type row selected in the tree | 38 ms; Back returned to `/repo-explorer` |

Ranking on the same map (match class | kind | name | project › slice):

- `Role` (164 matches; Types 148, Routes 8, Slices 8): `exact | type | Role | web-domain › Admin.Roles.Domain`, then prefixes in project order then name: `RoleContractMap` (web-application), `RoleContractMap.RoleProjection`, `RolePermissionSeed`, `RoleResolutionFailedException` (web-application), `RoleDetailsValidator`, `RoleIds` (web-contracts), `Role.Invariants`, `RoleCatalog`, `RolesModel` (web-domain), `RoleId` (web-ids), `RolesModel` (web-infrastructure), ...
- `RoleState` (13): `exact | type | RoleState | web-spa › Admin.Roles`, then the prefixes `RoleState.CreateRoleActionSet`, `.Action`, `.Handler`, ... (web-spa), then `RoleState_Contract_Actions_Should` (web-spa-integration-tests, later in the map).
- `Weather` (17): prefixes first (`WeatherForecasts` slice of api-application, of api-contracts, `WeatherForecastModule` of web-spa ...), then substrings (`GetWeatherForecastsHandler`, the route `GET api/weather-forecasts`, `GetWeatherForecasts`).
- `CRH` (1): `initials | type | CreateRole.Handler | web-application › Admin.Roles`. Initials ignore case (`crh` finds it too).
- `web-spa` (3 projects): `exact | project | web-spa`, then `prefix` `web-spa-integration-tests`, `web-spa-playwright-tests`.

### Evidence

- [evidence/repo-explorer-dark.png](evidence/repo-explorer-dark.png): the box on `Role`, a highlighted row and its preview, dark theme (retaken in fix pass 1; the location wraps after `/`).
- [evidence/repo-explorer-light.png](evidence/repo-explorer-light.png): the same, light theme.
- [evidence/repo-explorer-jump-box.png](evidence/repo-explorer-jump-box.png): the initials search `CRH`, light theme. Retaken in fix pass 1 (M1): the Name fact wraps as `TimeWarp.Architecture.Features.` / `Admin.Roles.Application.CreateRole.` / `Handler`, and the location after `/`.
- [evidence/readme.md](evidence/readme.md)

### Gates (final tree)

- `./bin/dev build`: green, 0 warnings, 0 errors.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-jump.render.cs`: 5/5 passed (new; ranking, initials, scopes/counts/cap, the box on the page, shortcut callback and Escape).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-jump.browser.cs`: 2/2 passed (new; real Ctrl+K and Meta+K, Escape returns focus, initials and exact ranking, a scope chip, Enter selects and navigates with no reload, Back and Forward).
- Also run because they render the page whose bar changed: `repo-explorer-keyboard.render.cs` 3/3, `repo-explorer-progress.render.cs` 3/3, `repo-explorer-recent.render.cs` 2/2, `repo-explorer-routes.render.cs` 7/7, `repo-explorer-route-tree.render.cs` 5/5, `repo-explorer-tree.render.cs` 9/9, `repo-explorer-plugin.render.cs` 14/14, `repo-explorer-layout.browser.cs` 3/3.
- `./bin/dev deps check`: not run (no package reference changed; the dev CLI has no such command). The full `./bin/dev test` is left to CI.

### Gates (fix pass 1, M1)

- `./bin/dev build`: green, 0 warnings, 0 errors.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-jump.render.cs`: 5/5 passed (edited; asserts one `<wbr>` per `/` in the preview location and per `.` in the full name, text content unchanged).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-jump.browser.cs`: 2/2 passed (covers RepoExplorerJumpBox, not edited).
- `./bin/dev deps check`: not run (no package reference changed).

### Gates (fix pass 3, CI red)

CI run 49886906676 (PR #26, head `7fe6a4c`) failed two browser tests. `Shortcut_Should_OpenTheBoxAndEscapeShouldGiveFocusBack` (repo-explorer-jump.browser.cs:134) pressed Ctrl+K before the jump box's first render had imported `repo-explorer-jump.js` and attached the shortcut. `LargeTree_Should_VirtualizeAndMoveAVisibleFocusFromTheKeyboard` (repo-explorer-large-tree.browser.cs, task 023) failed at :184 on this PR and at :168 on master's CI after PR #25 (run 49875676161), and on this PR's first attempt. Fixes:

- `repo-explorer-jump.js`: `attach` sets `data-shortcut="ready"` on the jump root and `detach` removes it. The browser test's `OpenAsync` waits for it before any key.
- `RepoExplorerJumpBox.razor`: the query is `@bind="Query" @bind:event="oninput" @bind:after="OnQueryChanged"` instead of `value="@Query" @oninput`. Only a bind makes the renderer take the browser's value as the input's current state. Without one, a render for an older key wrote that text back over letters typed since. On one CPU (`taskset -c 0`) the jump test failed 4 of 4 runs that way: `GTH` became `GH`, and `gettodohandler` became `getler`.
- `RepoExplorerTree.razor` (:184, ArrowUp twice): `OnRowFocus` leaves `ActiveRowKey` alone while `FocusPending`. The first move's showRow focus event could reach the server after the second key had moved on, and it took the tree back one row.
- `RepoExplorerTree.razor` (:168, Escape in the filter): `FocusActiveRowAsync` acts only once `SidebarTreeOnScreen` is a tree built after the key (`FocusRequestedOnTree`). An older render's `OnAfterRenderAsync` could otherwise consume the pending focus. It focused a row of the filtered tree, the filter-clear render replaced that row, and focus was left nowhere.

Gates on the final tree:

- `./bin/dev build`: green, 0 warnings, 0 errors.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-jump.browser.cs`: 2/2 passed (edited). Also 3/3 runs passed pinned to one CPU (`taskset -c 0`), where the tree before the `@bind` change failed 4/4.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-jump.render.cs`: 5/5 passed (covers RepoExplorerJumpBox).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-keyboard.render.cs`: 3/3 passed (covers RepoExplorerTree).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-tree.render.cs`: 9/9 passed (covers RepoExplorerTree).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-large-tree.browser.cs`: 2/2 passed (covers RepoExplorerTree), and 2/2 pinned to one CPU.
- `./bin/dev deps check`: not run (no package reference changed).
- No page changed how it looks, so the screenshots stay as they are. The fix changes input binding and focus timing only.

### Review (round 1)

General reviewer, effort 3. One open nit, M1: the jump preview's `overflow-wrap: anywhere` splits `Handler` so the CRH screenshot shows a lone `r`. Disposition is not written while M1 is open. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`.

### Review (round 2)

General reviewer, effort 1. Re-reviewed the fix delta (`28d959c`), not the whole task diff. M1 is fixed. No new findings. Final counts: nit 1 fixed, 0 open, 0 wontfix. Disposition: clean. Paths: `review/review-framework.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`. Gates were not re-run; the fix-pass record above covers the change.

### Review (round 3)

General reviewer, effort 1. Re-reviewed the fix delta since round 2 (`7f88ea3`), not the whole task diff: the jump query `@bind`, the shortcut-ready mark, and the sidebar focus guard. M1 stays fixed. No new findings. Final counts: nit 1 fixed, 0 open, 0 wontfix. Disposition: clean. Paths: `review/review-framework.md`, `review/round-3/general.md`, `review/round-3/merged.md`, `review/disposition.md`. Gates were not re-run; `### Gates (fix pass 3, CI red)` covers the change. Both screenshots were opened again; see `review/round-3/merged.md` Evidence.

### How to validate

Smoke:

1. Run the host on a large repository, for example `RepoExplorer__RepositoryRoot=<timewarp-architecture checkout> dotnet run -c Release --project source/timewarp-dev-tools-host`, and open `/repo-explorer`.
2. Focus the sidebar filter, press `Ctrl+K`, then `Escape`. Do it again with `Cmd+K` (Meta+K) from the Reload button.
3. Press `Ctrl+K` and type `Role`, then `RoleState`, then `CRH`, then `Weather`. Click the Types chip off and on.
4. Move with Up/Down, press Enter, then press the browser's Back.
5. Switch the OS or browser to the other colour scheme and open the box again.
6. Run the gates listed above, one file at a time. To check the fix-pass-3 races, also run `repo-explorer-jump.browser.cs` and `repo-explorer-large-tree.browser.cs` pinned to one CPU (`taskset -c 0 dotnet run --file …`).

Expect:

- The box opens with the query focused; Escape closes it and focus is back on the filter (or the Reload button).
- Results rank exact, then prefix, then substring, then initials; in a class, earlier projects in the map come first, then names A-Z. `CRH` shows `CreateRole.Handler` marked initials match.
- Each chip shows its kind's match count whether on or off; turning one off removes that kind from the list. The line at the right says "First 50 of N matches" past the cap.
- The highlighted row's kind, project › slice and `path:line` show at the right. Enter closes the box, the URL becomes the node's deep link, the tree row is selected and in view, the pane shows the node; Back returns to the previous pane without a reload.
- Typing stays immediate on about 3,900 types and no typed letter is lost, even on one CPU. The box reads well in light and dark.
- The one-CPU runs pass: the jump box's query holds every typed letter, and the large tree's two quick ArrowUp presses and its Escape from the filter each land focus on the expected row.

## Review

- Round 1: Blocked — open M1
- Fix pass 1: M1 fixed. `WrapAtSeparators` in RepoExplorerJumpBox.razor renders the preview's name, full name and location with a `<wbr>` after each `.` and `/`; `.jump-preview` uses `overflow-wrap: break-word` in place of `anywhere`, so a segment splits only when it alone is wider than the column. All three screenshots retaken on this tree: `repo-explorer-jump-box.png` (`Handler` whole), and `repo-explorer-light.png` and `repo-explorer-dark.png`, whose `Role` preview location had split `role` / `-permission-seed` before and now wraps after `/` and `-`.
- Round 2: Done
- Fix pass 3 (CI red): the jump-box shortcut race, the jump query's lost letters (`@bind`), and two sidebar-tree focus races from task 023 (an echoed focus event, and a pending focus taken by an older render). See `### Gates (fix pass 3, CI red)`.
- Round 3: Done
## Notes

- Follow-up, not fixed here: the sidebar filter (`RepoExplorerTree.razor`) and the Diagrams filter (`DiagramsPage.razor`) still use `value="@…" @oninput`, so fast typing on a slow circuit can lose letters there too. No test asserts on the typed text (the large-tree test only waits for the Clear button). The fix is the jump box's: `@bind:get` / `@bind:set` with `@bind:event="oninput"`.

- The search runs on the server (Blazor Server); each key is one round trip, which is the ~14 ms above on a local host. The index is built on the first open per map (the 63 ms first open) and reused; a render that changes neither the query nor the scopes reuses the last result.
- `CreateRoleHandler` itself has no match on timewarp-architecture: the type there is the nested `CreateRole.Handler`, and its short name carries the dot. `CRH` (initials) and `CreateRole` (prefix) find it.
- Empty query: the chips show every entry of each kind and the list is empty ("Type to search the map.").

## Learnings

- No misread. The implementer restatement matches the task: Ctrl+K and Cmd+K, Escape restores focus, the four rank classes with ties by project order then name, scope chips with counts, a capped list that states the total, Enter as the 020/021 deep link, responsive search on the large map, both themes, bUnit and a browser test, screenshots, and no version bump. "While a map is on screen" is the bound the page already uses: the box is on the bar only when a map is shown, and "from anywhere on the page" is the shortcut's reach while that map is up.

## Refactor proposal

- `RepoExplorerJumpBox` calls JS interop directly for the shortcut, focus and scroll, like `RepoExplorerTree` (task 023): presentational UI state under tw-blazor's exemption. If dev-tools adopts TWA0026, mark both with `[DirectComponentSideEffect("focus, shortcut and scroll")]`.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 90401980-6dad-409a-9afe-2ae8d46a90af, max-turns 500, Done — 2026-12-16T19:10:12Z
- Review oracle round 1: general only, effort 3, Grok. M1 open. 2026-12-17
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a28043-b719-7160-ac96-7ee4d2c0aedd, max-turns 200, artifacts general.md, merged.md — 2026-12-16T19:27:15Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session d346bd29-fa78-44d0-b309-c69f87d0a8b0, max-turns 500, Done — 2026-12-16T19:32:44Z
- Review oracle round 2: general only, effort 1, Grok. M1 fixed, disposition clean. The harness did not expose a vendor session id. 2026-12-17
- Implement oracle: implement-fix-3 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session dade9b2c-b5c1-43b7-8098-f60982987cb9, max-turns 500, Done — 2026-12-16T19:58:46Z
- Review oracle round 3: general only, effort 1, Grok. M1 still fixed, no new findings, disposition clean. The harness did not expose a vendor session id. 2026-12-17
