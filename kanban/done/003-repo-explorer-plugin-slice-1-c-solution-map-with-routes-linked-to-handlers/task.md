# Repo explorer plugin slice 1: C# solution map with routes linked to handlers

Size: M · Type: implement

## Description

First slice of a repo explorer plugin for TimeWarp DevTools. It is pointed at a local repository and shows a navigable map of that repository's projects, slices, types and endpoint routes, with each route linked to its Mediator handler.

The unit is the repository, not the solution. The .NET CLI and the org's dev CLI build without a solution file, so a repository does not have to have one. Slice 1 starts from the solution anyway: it reads the `.slnx` at the repository root. Mapping a repository that has no solution is a later slice.

The idea came from [Nodeway](https://nodeway.app/) (eval: [timewarp-intel 2026-11-22-nodeway](https://github.com/TimeWarpEngineering/timewarp-intel/blob/master/evaluations/2026-11-22-nodeway.md), verdicts in [PR #139](https://github.com/TimeWarpEngineering/timewarp-intel/pull/139)). Do not install or run Nodeway. It is closed source and has no license. The requirements below are the design input.

Placement: this plugin lives in this repository under the rule in `documentation/writing-a-plugin.md` (task 005). Its only inputs are published packages and local files it opens itself, and a C# solution map has no other domain repository.

## Goal (implementer restatement)

Ship a new DevTools plugin package, `TimeWarp.DevTools.RepoExplorer` (plugin id `repo-explorer`),
that a host points at one local repository folder. The plugin finds the `.slnx` at that folder's
root, opens it with Roslyn's MSBuild workspace, and renders a map: each project, its slices (by the
TWA0009 SliceRoot namespace rule), its types, and its `[ApiRoute]` endpoint routes. Every route
links to the type that handles its request through `IRequestHandler<TRequest, TResponse>`.
A missing folder, or a folder with no `.slnx`, shows a message on the page, not the shell's error
panel. The loader sits behind one interface so a later slice can discover projects without a
solution. No network, no AI, no disk cache. The abstractions gain no reference and the standalone
host stays on About.

Done means:

- The package packs, registers as `repo-explorer`, and renders in a test host.
- Against a fixture repository in this repo, the page lists its projects, slices, types and
  routes, and each route links to its handler.
- Missing path and no-`.slnx` each render a message without `data-qa="plugin-error"`.
- A test proves the plugin assembly references no HTTP client or AI package.
- The timewarp-architecture load time is recorded under `## Results`.
- `./bin/dev build` and the new runfiles pass.

## Requirements

- New Razor class library `source/timewarp-dev-tools-repo-explorer`, package `TimeWarp.DevTools.RepoExplorer`, packable with the other DevTools packages. Follow the layout of `source/timewarp-dev-tools-state` (task 007).
- A `DevToolsPlugin` with id `repo-explorer`. Project reference `TimeWarp.DevTools.Abstractions`. The plugin does not reference `TimeWarp.DevTools.Shell`.
- The host gives the plugin one repository root path when it registers the plugin (an option or configuration value). The option and the page name a repository, not a solution. The plugin does not browse the file system for a repository.
- Slice 1 finds the `.slnx` at that repository root and loads it. A missing or unreadable path, and a repository root with no `.slnx`, each show a message in the page and do not throw into the shell. Keep the loader behind one seam so a later slice can add project discovery with no solution.
- Load that `.slnx` through Roslyn. Use Roslynk if it is a published package that fits. A project reference into another checkout is not allowed.
- Show projects, slices, types and endpoint routes. Each route links to its Mediator handler. Read `tw-slice-isolation` and `tw-web-api-contracts` for how the org's repos lay out slices and declare routes, and name in `## Results` the rule the plugin uses to find each.
- Load timewarp-architecture's solution once and record the load time in `## Results`.
- Localhost only. The plugin makes no network call, uses no AI, and writes no cache.
- `TimeWarp.DevTools.Abstractions` gains no new reference.
- The standalone host stays on the About plugin. A test host registers this plugin.
- Tests are Jaribu runfiles under `tests/timewarp-dev-tools-tests`. They load a small fixture repository (a folder with a `.slnx`) in this repository, not another repository's checkout.
- Do not bump the repo version and do not cut a release.

## Acceptance criteria

- [x] `TimeWarp.DevTools.RepoExplorer` packs, registers as plugin id `repo-explorer`, and renders in a test host.
- [x] The map lists the fixture repository's projects, slices, types and routes.
- [x] Each fixture route links to its Mediator handler.
- [x] A missing repository path, and a repository root with no `.slnx`, each render a message, not `data-qa="plugin-error"`.
- [x] The load time on timewarp-architecture is recorded in `## Results`.
- [x] A test asserts the plugin assembly references no HTTP client or AI package.
- [x] `./bin/dev build` and the new test runfiles are green.

## Checklist

- [x] Project, package, and the `repo-explorer` plugin
- [x] Repository option and the loader for the root `.slnx` (Roslyn or Roslynk)
- [x] Map view: projects, slices, types, routes
- [x] Route to Mediator handler links
- [x] Fixture repository and Jaribu runfiles
- [x] Load time on timewarp-architecture recorded
- [x] Verified localhost only: no network, no AI, no cache

## Session

- Created: 817029 (2026-11-22)
- Groomed: b65fc23f-b8b9-40a1-9c9e-f246f9e62cb6 (2026-12-11). Dropped the Nodeway look, replaced the task 001 exception with the task 005 placement rule, and added the package names and acceptance criteria.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session d81afd14-ecda-4a1d-9e89-60fa0dadbe0c, max-turns 500, Done — 2026-12-11T03:46:19Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 2215acb7-415c-48f6-84ad-0122bb02a7f9, max-turns 500, Done — 2026-12-11T03:47:20Z
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7), session 01a26336-6bd7-77d3-b036-0f31c605b158, max-turns 200, artifacts review/round-1/general.md, review/round-1/merged.md — 2026-12-11T03:57:39Z
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a26336-6bd7-77d3-b036-0f31c605b158, max-turns 200, artifacts general.md, merged.md — 2026-12-11T03:58:59Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 8f906e81-e0a2-4601-a5a8-220732733ba6, max-turns 500, Done — 2026-12-11T04:00:50Z
- Review oracle: review-2 by reviewer-grok (grok, vendor xai, model grok-4.7), session 01a26342-c832-76c0-a66f-06ea13c45427, max-turns 80, artifacts review/round-2/general.md, review/round-2/merged.md, review/disposition.md — 2026-12-11T04:04:08Z

## Results

Adds `TimeWarp.DevTools.RepoExplorer` (`source/timewarp-dev-tools-repo-explorer`), a DevTools plugin with
id `repo-explorer`. The host passes one repository root (`devtools.AddRepoExplorer(path)`, or the
configuration key `RepoExplorer:RepositoryRoot`). The plugin opens the `.slnx` at that root with
Roslyn's `MSBuildWorkspace` and renders the repository's projects, slices, types and `[ApiRoute]`
routes. Each route links to the type that handles its request. A missing path, a root with no
`.slnx`, and a load that throws each show a message on the page, not the shell's error panel.
The loader sits behind `IRepositoryLoader`, so a later slice can add project discovery for a
repository with no solution. The map is kept in memory only. The plugin maps no endpoint and
references no HTTP client or AI package. A test asserts both. `TimeWarp.DevTools.Abstractions`
gains no reference, and the standalone host stays on About. Tests load a fixture repository at
`tests/fixtures/repo-explorer/sample-repository`.

- **Roslynk:** not used. `TimeWarp.Roslynk` ships only as a dotnet tool (`PackAsTool`) on the
  private feed and has no library API. The plugin references `Microsoft.CodeAnalysis.Workspaces.MSBuild`
  and `Microsoft.CodeAnalysis.CSharp.Workspaces` 5.12.0 directly. The MSBuild workspace reference is
  `PrivateAssets="none"`, so its out-of-process `BuildHost` contentFiles reach the host's output.
- **Projects rule:** every C# project in the root `.slnx`. A multi-targeted project is listed once.
- **Slice rule** (tw-slice-isolation, TWA0009): the type's namespace under SliceRoot.
  SliceRoot is `build_property.TimeWarpSliceRoot` when the project sets it, else `{RootNamespace}.Features`.
  Trailing `Pages`, `Components` and `Application` segments are stripped. The slice whose whole id is
  `Applications` is Platform (as TWA0009's `id == PlatformSliceId`); `Applications.Widgets` is a Product
  slice. The bare SliceRoot is Substrate, and any namespace outside SliceRoot is Outside.
- **Types rule:** named types declared in the project's own documents. A partial type is listed once.
  Source-generated types, including Razor components, are not listed in this slice.
- **Route rule** (tw-web-api-contracts): a type with `[ApiRoute(template, HttpVerb.X)]`, matched
  by attribute name so it is found even when the contracts generator did not run. The template is
  the first argument's constant value, and the verb is the second argument's member name.
- **Handler rule:** a non-abstract type that implements `IRequestHandler<TRequest, TResponse>`.
  The route links to it when `TRequest` is the route's request type, matched on assembly name plus
  fully qualified name, because contracts and handlers usually sit in different projects.
- **Load time on timewarp-architecture** (`master` at 97f1ca33e, already restored): **33,509 ms**
  for 54 projects, 3,580 types, 83 routes. 79 routes link to a handler. The 4 without one
  (`CreateTodoItem`, `UpdateTodoItem`, `DeleteTodoItem`, `GetCurrentUser`) have no `IRequestHandler`
  in that repository; the todo-item routes are `[ClientOnlyContract]`. 2 workspace diagnostics
  ("project reference without a matching metadata reference"). The load left that checkout's
  `git status` clean. The fixture repository loads in about 2.5 s.
- **Localhost only:** no endpoint, no `HttpClient`, no AI package, nothing written to disk by the
  plugin. MSBuild's design-time build may touch the loaded repository's ignored `obj/` folders.
- **Pack:** `./bin/dev pack` produced `TimeWarp.DevTools.RepoExplorer.1.0.0-beta.3.nupkg` and
  verified the packed set. No version bump.
- **Evidence:** [evidence/repo-explorer-page.png](evidence/repo-explorer-page.png) (full page, for
  `RepoExplorerPage.razor`) and [evidence/imports.png](evidence/imports.png) (first viewport, for `_Imports.razor`)
  show `/repo-explorer` on the fixture repository,
  from a throwaway host in `/tmp` (the standalone host stays on About). Lines in [evidence/readme.md](evidence/readme.md).
- **Follow-ups:** a repository with no solution (project discovery behind `IRepositoryLoader`);
  source-generated and Razor component types; the 33 s load on a large solution could compile
  projects in parallel.

### Review

Round 1 (effort 3, roster general) raised two findings. The Goal restatement matches the original task. No misread.

- Ledger: [review/round-1/merged.md](review/round-1/merged.md). Framework: [review/review-framework.md](review/review-framework.md).
- Counts at the end of round 1: bug 1 open, nit 1 open, 0 fixed, 0 wontfix.
- M1: `SliceRule.Assign` treats any namespace under `Applications` as Platform. TWA0009 is Platform only when the slice id is exactly `Applications`.
- M2: `evidence/repo-explorer.png` was an older capture (2,465 ms, pre-region line numbers). The other two shots match the current page.

Fix pass (implement-fix-2) for round 1:

- M1 fixed: `SliceRule.Assign` marks Platform only when the whole slice id (after stripping
  `Pages`, `Components`, `Application`) is `Applications`. `slice-rule.assign.cs` gains
  `NamespaceUnderApplications_Should_BeProduct` (`MyApp.Features.Applications.Widgets` → Product
  `Applications.Widgets`) and a `MyApp.Features.Applications.Application` → Platform case.
- M2 fixed: `evidence/repo-explorer.png` deleted and dropped from Results and `evidence/readme.md`.
  The two remaining shots match the current source. The fixture has no namespace under
  `Applications.`, so the page renders the same and needs no new capture.
- Gates on this pass: `./bin/dev build` succeeded;
  `dotnet run --file tests/timewarp-dev-tools-tests/slice-rule.assign.cs` 7/7 passed;
  `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-plugin.render.cs` 11/11 passed
  (covers `SliceRule` through the fixture). `./bin/dev test` takes no file argument, so each ran alone.

Round 2 (effort 1, roster general) re-checked that fix and the two evidence pages. Disposition is clean. No new findings.

- Ledger: [review/round-2/merged.md](review/round-2/merged.md). Disposition: [review/disposition.md](review/disposition.md).
- Final counts: bug 1 fixed, nit 1 fixed, 0 open, 0 wontfix.
- M1 fixed: whole slice id compared to `Applications`.
- M2 fixed: stale screenshot removed; the two remaining shots still match the fixture page.
- Gates were not re-run. The fix-pass record above covers the delta.

### How to validate

Gates run on this pass:

- `./bin/dev build`: succeeded.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-plugin.render.cs`: 11/11 passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer.references.cs`: 2/2 passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/slice-rule.assign.cs`: 7/7 passed (fix pass).
- `dotnet run --file tests/timewarp-dev-tools-tests/dev-tools-contract.references.cs`: 2/2 passed (abstractions gain no reference).
- `./bin/dev pack`: packed set verified, includes `TimeWarp.DevTools.RepoExplorer`.
- `./bin/dev test` takes no file argument, so each runfile ran alone with `dotnet run --file`, one after another.
- `./bin/dev deps check`: not a command in this dev CLI. The change adds two package versions to `Directory.Packages.props`.

Smoke:

1. `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-plugin.render.cs`
   Expect: 11 passed. It restores the fixture, so the first run takes about 10 s.
2. Register the plugin in any host with
   `devtools.AddRepoExplorer("<path>/tests/fixtures/repo-explorer/sample-repository")` and open `/repo-explorer`.
   Expect: two projects, slices Admin.Roles, Todos, Applications (Platform), Substrate and Outside slices,
   four routes, three handler links that scroll to the handler's entry, and `No handler` on `DELETE api/todos/{TodoId}`.
3. Point it at a folder that does not exist, then at `.../sample-repository/source`.
   Expect: "does not exist", then "No .slnx file at the repository root". Neither shows the shell's error panel.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

- Filed by Amina on Steven's approval, 2026-11-22.
- Steven dropped the Nodeway look on 2026-12-11.
- Steven 2026-12-11: it is a Repo Explorer, not a Solution Explorer. A solution is not required, and slice 1 starts with one.
- `./bin/dev test` takes no file arguments. Run each test file with `dotnet run --file`, one after another.
