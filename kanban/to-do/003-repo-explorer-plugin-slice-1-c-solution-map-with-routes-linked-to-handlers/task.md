# Repo explorer plugin slice 1: C# solution map with routes linked to handlers

Size: M · Type: implement

## Description

First slice of a repo explorer plugin for TimeWarp DevTools. It is pointed at a local repository and shows a navigable map of that repository's projects, slices, types and endpoint routes, with each route linked to its Mediator handler.

The unit is the repository, not the solution. The .NET CLI and the org's dev CLI build without a solution file, so a repository does not have to have one. Slice 1 starts from the solution anyway: it reads the `.slnx` at the repository root. Mapping a repository that has no solution is a later slice.

The idea came from [Nodeway](https://nodeway.app/) (eval: [timewarp-intel 2026-11-22-nodeway](https://github.com/TimeWarpEngineering/timewarp-intel/blob/master/evaluations/2026-11-22-nodeway.md), verdicts in [PR #139](https://github.com/TimeWarpEngineering/timewarp-intel/pull/139)). Do not install or run Nodeway. It is closed source and has no license. The requirements below are the design input.

Placement: this plugin lives in this repository under the rule in `documentation/writing-a-plugin.md` (task 005). Its only inputs are published packages and local files it opens itself, and a C# solution map has no other domain repository.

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

- [ ] `TimeWarp.DevTools.RepoExplorer` packs, registers as plugin id `repo-explorer`, and renders in a test host.
- [ ] The map lists the fixture repository's projects, slices, types and routes.
- [ ] Each fixture route links to its Mediator handler.
- [ ] A missing repository path, and a repository root with no `.slnx`, each render a message, not `data-qa="plugin-error"`.
- [ ] The load time on timewarp-architecture is recorded in `## Results`.
- [ ] A test asserts the plugin assembly references no HTTP client or AI package.
- [ ] `./bin/dev build` and the new test runfiles are green.

## Checklist

- [ ] Project, package, and the `repo-explorer` plugin
- [ ] Repository option and the loader for the root `.slnx` (Roslyn or Roslynk)
- [ ] Map view: projects, slices, types, routes
- [ ] Route to Mediator handler links
- [ ] Fixture repository and Jaribu runfiles
- [ ] Load time on timewarp-architecture recorded
- [ ] Verified localhost only: no network, no AI, no cache

## Session

- Created: 817029 (2026-11-22)
- Groomed: b65fc23f-b8b9-40a1-9c9e-f246f9e62cb6 (2026-12-11). Dropped the Nodeway look, replaced the task 001 exception with the task 005 placement rule, and added the package names and acceptance criteria.

## Notes

- Filed by Amina on Steven's approval, 2026-11-22.
- Steven dropped the Nodeway look on 2026-12-11.
- Steven 2026-12-11: it is a Repo Explorer, not a Solution Explorer. A solution is not required, and slice 1 starts with one.
- `./bin/dev test` takes no file arguments. Run each test file with `dotnet run --file`, one after another.
