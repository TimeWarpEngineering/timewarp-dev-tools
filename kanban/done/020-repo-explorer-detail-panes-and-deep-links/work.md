# Work: 020 Repo Explorer detail panes and deep links

## Goal (implementer restatement)

Card `019` gave the Repo Explorer a sidebar tree and an overview, but a selected node shows only a
one-line summary and nothing has a URL. This card gives each project, slice and type its own pane in
the detail area and its own URL under `/repo-explorer/…`, so a person can bookmark or send a link,
reload it, and use Back and Forward.

Acceptance, in my words:

- **Panes.** Project pane: name, relative path, slice root, type count, the project's slices (tier,
  type count), its types (kind, name, `path:line`), and the workspace diagnostics whose text names
  the project file. Slice pane: label, tier, parent project, its types (kind, name, location). Type
  pane: full name, kind, project, slice, `path:line`, and a plain list of the routes whose request or
  handler is this type. Every pane carries breadcrumbs `repository › project › slice › type`, each
  part a link. The overview stays at the base URL `/repo-explorer`; a repository with no routes
  still reads complete there.
- **URLs.** `projects/{project}`, `projects/{project}/slices/{slice}`, `types/{type}` under the
  plugin's sub-path. Each segment is a slug: lowercase, then `.`, `` ` ``, `+`, `<`, `>`, `/` become
  `-`, then runs of `-` collapse. The exact rule goes in `## Results` with a round-trip test (every
  node's URL resolves back to that node).
- **Tree and URL agree.** Clicking a tree row changes the URL with no page reload; loading a URL
  (cold) waits for the configured repository's map (loading message meanwhile), then selects the
  node and opens its project and slice in the tree. Back and Forward move between panes. No
  `?repo=`; a link never starts a load of another repository (D2).
- **Unknown node.** A URL naming a project, slice or type the map does not have shows a message in
  the detail pane (not the shell's error panel) and the tree keeps working.
- **Scope.** Interactions are `RepoExplorerState` actions. No change to the loader, the map records
  or the test-project rule. The handler `#type-…` anchor stays (card `021` retires it). No version
  bump, no release.
- **Tests and evidence.** bUnit tests for route matching and the slug rule; a Playwright test for
  cold deep links, Back/Forward and the unknown node; screenshots in both themes at 1886 and 1280;
  `./bin/dev build` green; the existing repo explorer runfiles pass.

## Review

- Round 1: Done
- Round 2: Done
- Round 3: Done
## Notes

- `NodeRoute` (`map/node-route.cs`) owns the slug rule, the three node sub-paths and `Match`
  (sub-path → `NodeRouteMatch`: the overview, a `NodePath`, or a message). `NodePath` is a node with
  its project and slice (breadcrumbs, opening the tree), plus `DiagnosticsOf` and `RoutesOf` for the
  panes. No map record, loader or `TestProjectRule` change.
- State: `RouteSubPath` (the sub-path `FollowRoute` last applied) and `RouteMessage` (the unknown-node
  message). New actions `FollowRoute(subPath)` (select the node, add its project and slice to
  `ExpandedNodes`, turn Hide tests off when the node is in a test project, or record the message) and
  `NavigateToNode(href)` (its handler injects `NavigationManager` and calls `NavigateTo`, a
  client-side navigation that adds a history entry; it accepts only a site path). `SelectNode` lost
  its `reveal` flag: `FollowRoute` does the opening now. `ToggleNode` and `SelectNode` clear
  `RouteMessage`. `Adopt` clears `RouteSubPath` whenever a load brings a map, so the page applies
  the URL again to the new map (Reload).
- Flow: the shell's `PluginHost` cascades a new `DevToolsPluginContext` on every navigation; the
  page's `OnParametersSetAsync` dispatches `FollowRoute` when the sub-path differs from
  `RouteSubPath` and a map is on screen. On a cold load that runs after `LoadRepository`, so the
  loading line shows first and the link resolves against the configured repository (D2). A tree
  click dispatches `ToggleNode`/`SelectNode`, then `NavigateToNode` unless the node is already the
  URL. Opening another repository from the chooser navigates to the base URL (the overview).
- The detail pane moved into its own component, `components/RepoExplorerDetail.razor` (with its own
  isolated stylesheet), so the page stays well under the 500-line limit; it is presentational and
  every way out of it is a plain link to a node URL (middle-click and copy link work; a left click is
  Blazor's client-side navigation, which `FollowRoute` follows). Counts and times print through
  `components/display-text.cs`, shared by both components.
- The one-line summary (name, kind, `path:line`) stays under the breadcrumbs; the node pane replaces
  the overview, which now shows only at the base URL. The routes table and its handler link with the
  `#type-…` anchor stay in the overview for card `021`; the link's path is now the handler's type
  URL (`/repo-explorer/types/{slug}#type-…`), so it opens the type's pane, and the request column
  links to the request type.
- Evidence-gate park (2026-12-16): the walk parked asking for `evidence/imports.png` for
  `components/_Imports.razor` (two `@using` lines added). `_Imports.razor` renders nothing; the
  gate now excludes it (timewarp-ganda `fd7bd4ef8`, `IsRenderedRazor` in
  `walk-evidence-gate.routes.cs`), and the installed `ganda` was built after that commit. The resume
  pass changed no product file, so the gates below still describe this tree.
- Shell link colour: the shell has no link token, so the detail stylesheet uses the Diagrams
  viewport's accent pair (`#2f5fc4` light, `#8aa4f0` dark).
- CI fix pass 1 (2026-12-16): PR #20 CI run 49798723757 failed
  `TestProjectLink_Should_ShowTestProjectsSoItsRowShows` (pane stayed `overview` after the test
  navigated to `types/app-tests-ordertests`). The cause was a race in the page. The overview shows as
  soon as `LoadRepository` adopts the map, but the cold load's `FollowRoute("")` runs only after
  that, in the first `OnParametersSetAsync`. A navigation landing in between dispatches a second
  `FollowRoute`, and when the stale `""` follow finished last it left the overview selected with no
  later parameter change to re-follow. `FollowRouteAsync` in `RepoExplorerPage.razor` now re-reads
  the current sub-path after each dispatch and follows until `RouteSubPath` matches it, so the last
  finisher always applies the URL on screen. The page looks the same, so the existing evidence
  still covers it.

## Spec corrections

- Original (Deep links): "a type's full name and a slice's label become a slug by lowercase, then
  `.`, `` ` ``, `+`, `<`, `>` and `/` to `-`, then collapse repeated `-`."
  Change: whitespace also becomes `-`. Reason: the outside tier's label is "Outside slices", and a
  generic full name prints "Pair<TKey, TValue>"; without it those URLs carry `%20`. The rule stays
  lowercase, stable and idempotent; the goal (dot-free, linkable segments) is unchanged.
- Original (Deep links): "`projects/{name}`". Change: the project segment is the slug of the project
  name, by the same rule. Reason: a project named like `Company.Product.Web` has a dot, which
  `{*SubPath:nonfile}` refuses as a last segment, the same reason the spec gives for slugs. For the
  org's kebab-case project names the slug is the name.

## Checklist additions

- [x] `node-route.match.cs`: the slug rule, the route match and its messages, the round trip of
  every node, project diagnostics and type routes (pure, no Roslyn).
- [x] Plugin readme documents the panes and the URL scheme.
- [x] `repo-explorer-plugin.render.cs` and `repo-explorer-tree.render.cs` updated for the handler
  link's new path and the type pane replacing the overview.

## Refactor proposal

- The tree does not scroll a selected row into view on a cold link; in a large repository the row
  can be below the sidebar's fold (the evidence scrolled it). A small presentational JS call (or
  `ElementReference.FocusAsync` on the selected row) after `FollowRoute` would fix it. Not in this
  card's acceptance; worth a follow-up card or folding into `021`.
- Slugs that collide (two names differing only in folded characters, e.g. `Foo.Bar` and `Foo+Bar`)
  open the first node in map order. None seen in `timewarp-architecture`; a suffix rule like the
  anchors' (`-2`) would make every node reachable if it ever matters.

## Results

The Repo Explorer now gives every project, slice and type its own pane and its own URL. The detail
pane shows breadcrumbs (repository › project › slice › type, each a link) over the node's one-line
summary and its pane: a project's relative path, slice root, type count, slices (tier, type count),
types (kind, name, `path:line`) and the workspace diagnostics that name its project file; a slice's
tier, project, and types; a type's full name, kind, project, slice, `path:line`, and the routes that
name it as their request or handler. The overview stays at `/repo-explorer` and still reads complete
for a repository with no routes. Deep links live under the plugin's sub-path —
`projects/{project}`, `projects/{project}/slices/{slice}`, `types/{type}` — with slug segments, so a
click in the tree changes the URL without a reload, a cold load of a URL waits for the configured
repository's map and then selects the node with the tree opened to it, Back and Forward move between
panes, and a URL naming an unknown node shows a message in the pane while the tree keeps working.
Every interaction is a `RepoExplorerState` action (`FollowRoute`, `NavigateToNode`, plus the
existing `ToggleNode`/`SelectNode`). No loader, map-model or test-project-rule change; no version
bump, no release.

### Slug rule

`NodeRoute.Slug(text)`: lowercase (invariant culture); then each `.`, `` ` ``, `+`, `<`, `>`, `/`
and each whitespace character becomes `-`; then each run of `-` becomes a single `-`. Nothing is
trimmed. The rule is idempotent, so a URL segment is matched by slugging it (after URL unescape) and
comparing with the slug of each project name, slice label or type full name, in map order; the first
match wins. Examples: `Sample.Features.Todos.GetTodo.Query` → `sample-features-todos-gettodo-query`,
`Ns.Box<T>` → `ns-box-t-`, `Ns.Pair<TKey, TValue>` → `ns-pair-tkey,-tvalue-`, `Outside slices` →
`outside-slices`. The round trip (every node's sub-path matches back to that node, and every
segment is dot-free) is `EveryNode_Should_RoundTripThroughItsSubPath` in `node-route.match.cs`.

### Evidence

- [evidence/readme.md](evidence/readme.md)
- [evidence/repo-explorer-type-dark-1886.png](evidence/repo-explorer-type-dark-1886.png)
- [evidence/repo-explorer-type-light-1886.png](evidence/repo-explorer-type-light-1886.png)
- [evidence/repo-explorer-type-dark-1280.png](evidence/repo-explorer-type-dark-1280.png)
- [evidence/repo-explorer-type-light-1280.png](evidence/repo-explorer-type-light-1280.png)
- [evidence/repo-explorer-project-light-1886.png](evidence/repo-explorer-project-light-1886.png)
- [evidence/repo-explorer-project-dark-1280.png](evidence/repo-explorer-project-dark-1280.png)
- [evidence/repo-explorer-slice-dark-1886.png](evidence/repo-explorer-slice-dark-1886.png)
- [evidence/repo-explorer-slice-light-1280.png](evidence/repo-explorer-slice-light-1280.png)
- [evidence/repo-explorer-unknown-light-1886.png](evidence/repo-explorer-unknown-light-1886.png)
- [evidence/repo-explorer-unknown-dark-1280.png](evidence/repo-explorer-unknown-dark-1280.png)

### Gates

- `./bin/dev build`: green, 0 warnings, 0 errors (final tree).
- `./bin/dev test <files>` is not available (`test` lists no `files` parameter), so each file ran
  with `dotnet run --file`, one after another:
- `dotnet run --file tests/timewarp-dev-tools-tests/node-route.match.cs`: 4/4 passed (new).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-routes.render.cs`: 7/7 passed (new, bUnit).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-deep-links.browser.cs`: 4/4 passed (new, Playwright).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-tree.render.cs`: 7/7 passed (edited).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-plugin.render.cs`: 14/14 passed (edited).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-layout.browser.cs`: 3/3 passed (covers the page and the handler link).
- `dotnet run --file tests/timewarp-dev-tools-tests/standalone-host.browser.cs`: 5/5 passed (covers the page in the standalone host).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer.references.cs`: 2/2 passed (the plugin still references no HTTP client or shell).
- `./bin/dev deps check`: not run (no package reference changed; the dev CLI has no such command).
- CI fix pass 1 (page change only, no test file edited; covering files by `RepoExplorerPage`):
  `./bin/dev build`: green, 0 warnings, 0 errors.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-routes.render.cs`: 7/7 passed (holds the CI failure).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-tree.render.cs`: 7/7 passed.
- CI fix pass 2 (CI run 49801680827 red: `HandlerTypeLink_Should_ListItsRouteAsTheHandler` and
  `TestProjectLink_Should_ShowTestProjectsSoItsRowShows` in `repo-explorer-routes.render.cs`).
  Reproduced locally: 2 of 3 runs failed before the fix. Cause was the test harness, not the page.
  bUnit 2.15's `NavigateToCore` sets `Uri` in a work item it queues on the renderer's dispatcher.
  `RoutedPage.FollowAsync` read the URL from the test thread, so it could hand the page the old
  sub-path. A trace of the page's follow loop showed the page following `sub=` after the test
  navigated to `types/app-tests-ordertests`. Fix: `FollowAsync` reads the URL inside its own
  dispatcher work item, which runs after bUnit's. The handler test waits on the pane's
  `data-node-key` (`WaitForNode`), because the pane kind is already `type` before the follow lands.
  No product change.
  `./bin/dev build`: green, 0 warnings, 0 errors.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-routes.render.cs`: 7/7 passed, 6 runs in a row (edited).

### How to validate

Smoke:

1. `./bin/dev run ../timewarp-architecture` (or any repository with a `.slnx`) and wait for the map
   on http://localhost:5290/repo-explorer.
2. In the tree, open `web-application`, then `Admin.Roles`, then click `CreateRole.Handler`. Watch
   the address bar after each click. Press Back twice, then Forward.
3. Click each breadcrumb, a slice link in the project pane, and a type link in the slice pane.
4. Open a new tab at
   `http://localhost:5290/repo-explorer/types/timewarp-architecture-features-admin-roles-application-createrole-handler`,
   then reload it. Do the same for `/repo-explorer/projects/web-application/slices/admin-roles`.
5. Open `/repo-explorer/types/no-such-type`, then click any project in the tree.
6. On the overview, click a handler link in the routes table. Run once on this repository
   (`./bin/dev run`, no routes) and open `/repo-explorer`.

Expect:

- Each click changes the URL to `/repo-explorer/projects/…`, `…/slices/…` or `/repo-explorer/types/…`
  with no page reload; the pane follows; Back and Forward step through the same panes and URLs.
- The type pane shows the full name, kind, project and slice links, `path:line`, and
  `POST api/admin/roles` as a route it handles; the project pane its slices and types tables and
  its diagnostics; the slice pane its tier, project and types. Breadcrumbs link up the chain.
- A new tab on a deep link shows "Loading the repository..." until the map is in, then the pane,
  with the node's project (and slice) open in the tree and its row highlighted; a reload restores
  the same pane. No other repository is loaded.
- The unknown link shows "No type “no-such-type” in this repository." in the pane, not an error
  panel; the tree still opens and selects nodes, and the click replaces the message.
- The handler link opens the handler type's pane (URL `/repo-explorer/types/…#type-…`).
- A repository with no routes shows "0 (no [ApiRoute] routes in this repository)" on the overview
  and "No [ApiRoute] route names this type…" on a type pane.

### Review

Round 1, effort 3, roster general (one reviewer). Counts: bug 0 open / 0 fixed / 0 wontfix, suggestion 0, nit 0. Disposition at the time: clean (no findings).

Round 2, effort 1, roster general (one reviewer), delta `2293b54` only. Counts: bug 0 open / 0 fixed / 0 wontfix, suggestion 0, nit 0. Disposition at the time: clean (no findings across both rounds). Paths: `review/review-framework.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`. Round 1 files were not overwritten. This review read the follow-loop diff, the `FollowRoute` handler, and the CI-fix gates recorded above; it did not re-run `./bin/dev build`, the runfiles, or `ganda repo audit`. It viewed `evidence/repo-explorer-type-dark-1886.png`.

Round 3, effort 1, roster general (one reviewer), delta `f7b84e6` only. Counts: bug 0 open / 0 fixed / 0 wontfix, suggestion 0, nit 0. Disposition: clean (no findings across all three rounds). Paths: `review/review-framework.md`, `review/round-3/general.md`, `review/round-3/merged.md`, `review/disposition.md`. Earlier round files were not overwritten. This review read the harness diff, bUnit's `NavigateToCore` (decompiled; `Uri` is set on the renderer dispatcher, and with no location-changing handler that assignment does not yield), and the CI-fix-pass-2 gates recorded above; it did not re-run `./bin/dev build`, the runfiles, or `ganda repo audit`. It viewed `evidence/repo-explorer-type-dark-1886.png`.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session e5e692aa-1a0f-473d-aa2b-35725a8a250d, max-turns 500, Done — 2026-12-16T08:12:50Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session e279e80e-2252-4ee2-9d31-84116332e466, max-turns 500, Done — 2026-12-16T08:13:22Z
- Evidence gate: parked at the evidence gate: missing source/timewarp-dev-tools-repo-explorer/components/_Imports.razor (evidence/imports.png)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 1dc47a17-db5e-4945-b468-617566f39ab9, max-turns 500, Done — 2026-12-16T12:25:17Z
- Review oracle: grok, round 1, effort 3, roster general, disposition clean (2026-12-16). No vendor session id in the walk prompt.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a27ed1-351f-7ef2-b5f7-275614e023f8, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-16T12:39:35Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 735dc7a8-73e8-4c9b-a891-b59abfcc2c3c, max-turns 500, Done — 2026-12-16T12:49:43Z
- Review oracle: grok, round 2, effort 1, roster general, disposition clean (2026-12-16). No vendor session id in the walk prompt. Artifacts: `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.
- Implement oracle: implement-fix-3 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 51bfc122-8321-4874-b823-d077b4b32a81, max-turns 500, Done — 2026-12-16T13:13:39Z
- Review oracle: grok, round 3, effort 1, roster general, disposition clean (2026-12-16). Session `01a27efd-1d69-7370-916d-cd4448677a26`. Artifacts: `review/round-3/general.md`, `review/round-3/merged.md`, `review/disposition.md`.

## Learnings

The goal restatement treats every URL segment as a slug, including the project. The task writes that route as `projects/{name}` and gives the slug rule for a type's full name and a slice's label. `## Spec corrections` records the project change: a dotted project name is a dotted last segment, which `{*SubPath:nonfile}` refuses. The restatement's fold list matches the task: dot, backtick, plus, angle brackets, and slash. Results and Spec corrections also fold whitespace, and the restatement still lists the task's characters.

The restatement's "diagnostics whose text names the project file" matches the map: workspace diagnostics are plain messages (`RepositoryLoad.Diagnostics`), so the text of the project path is the attribution the map has.

Round 2 compared the restatement with the task again. No new mismatch. The slug notes above still stand; the follow-loop fix does not change them.

Round 3 compared the restatement with the task again. No new mismatch. The slug notes above still stand; the routes-harness fix does not change panes, slugs, or URLs.

## Blocked

2026-12-16: parked at the evidence gate: missing source/timewarp-dev-tools-repo-explorer/components/_Imports.razor (evidence/imports.png)
