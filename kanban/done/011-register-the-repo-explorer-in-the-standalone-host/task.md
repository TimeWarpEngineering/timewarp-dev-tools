# Register the Repo Explorer in the standalone host

## Description

The Repo Explorer plugin (task 003) reads a local repository and needs no running app and no AppHost. Today only test hosts register it, so nobody can open it. The standalone host in `source/timewarp-dev-tools-host` exists so DevTools can run on its own, and it shows only the About plugin.

Register the Repo Explorer in that host and let `./bin/dev run` say which repository to map. With no path, it maps this repository.

The host stays unpacked. Task 005 decided this repository publishes no default host package, and this task does not change that. The State plugin is not added here: it needs an app that posts to it.

## Goal (implementer restatement)

Make the Repo Explorer usable without writing a host: the standalone host registers it ahead of
About, and `./bin/dev run [path]` maps a chosen repository (default: this one).

Done when:
- The host project references the repo explorer project and calls `AddRepoExplorer()` (no path, so
  it reads `RepoExplorer:RepositoryRoot`). No State reference; `IsPackable` stays false.
- `dev run` has one optional `path` parameter. A relative path resolves against the caller's
  current directory; no path means `Git.FindRoot()`. The path reaches the host as the environment
  variable `RepoExplorer__RepositoryRoot`, no settings file, and the command prints it beside the URL.
- `/_devtools/plugins` lists `repo-explorer` then `about`; `/` renders the Repo Explorer.
- A host started with no configured path renders the plugin's missing-path message, not the error
  panel, and About still renders.
- Tests (`standalone-host.browser.cs`, `repo-explorer-plugin.render.cs`), comments in
  `state-plugin.render.cs` and the host `program.cs` Design region, the readme, and the `run` route
  description reflect this. No version bump, no release, no host package.

## Requirements

- `source/timewarp-dev-tools-host` references the `timewarp-dev-tools-repo-explorer` project and calls `AddRepoExplorer()` in the `AddTimeWarpDevTools` callback. The path comes from configuration key `RepoExplorer:RepositoryRoot`, which that overload already reads.
- `./bin/dev run` takes an optional repository path. Follow the dev CLI's Nuru route conventions for the parameter (read `tw-nuru`). A relative path resolves against the directory the command was run from. With no path, the command passes this repository's root, from `Git.FindRoot()`.
- The command hands the path to the host through configuration (an environment variable or a command-line configuration argument for `RepoExplorer:RepositoryRoot`). It does not write a settings file.
- The command prints the repository it maps beside the URL.
- When the host is started with `dotnet run --project` and no configured path, the page shows the plugin's own message for a missing path. The host still starts and About still works.
- Plugin order in the navigation: Repo Explorer, then About. `/` opens the Repo Explorer.
- The host does not reference `TimeWarp.DevTools.State`.
- The host project stays `IsPackable` false.
- Update `standalone-host.browser.cs`: `GET /_devtools/plugins` lists `repo-explorer` and `about`. Update the comments in `state-plugin.render.cs` and `repo-explorer-plugin.render.cs` that say the standalone host stays on About, and the Design region in the host's `program.cs`.
- Update `readme.md` ("Run the standalone host") and the description on the `run` route.
- Do not bump the repo version and do not cut a release.

## Acceptance criteria

- [x] `./bin/dev run` starts the host and `/` renders the Repo Explorer map of this repository.
- [x] `./bin/dev run <path>` maps the repository at that path, absolute or relative.
- [x] `GET /_devtools/plugins` lists `repo-explorer` then `about`.
- [x] The host started with no configured path renders the missing-path message, not `data-qa="plugin-error"`.
- [x] `./bin/dev pack` output has no host package.
- [x] `./bin/dev build` is green and the standalone host, repo explorer, and state plugin runfiles are green.

## Checklist

- [x] Host references the plugin and calls `AddRepoExplorer()`
- [x] `dev run` path parameter and default
- [x] Tests and comments updated
- [x] Readme and route description updated

## Results

The standalone host (`source/timewarp-dev-tools-host`) now registers the Repo Explorer ahead of About,
so `/` opens a map of a local repository. The host references the `timewarp-dev-tools-repo-explorer`
project and calls `AddRepoExplorer()` with no path, so the plugin reads `RepoExplorer:RepositoryRoot`
from configuration. `./bin/dev run [path]` takes an optional repository path. A relative path
resolves against the caller's directory, and no path means this repository (`Git.FindRoot()`).
The command passes the path to the host as the environment variable `RepoExplorer__RepositoryRoot`,
writes no settings file, and prints `Repo Explorer: <path>` under the URL. A path that is not a
directory fails before the build. A host started with `dotnet run --project` and no configured path
shows the plugin's "No repository is configured" message, and About still works. The host stays
`IsPackable` false and does not reference State. The tests, the comments that said the host stays
on About, the host's Design region, the readme, and the `run` route description are updated. No
version bump.

Gates:
- `./bin/dev build`: succeeded, 0 warnings, 0 errors.
- `dotnet run --file tests/timewarp-dev-tools-tests/standalone-host.browser.cs`: 3/3 passed (`./bin/dev test` takes no file arguments).
- `dotnet run --file tests/timewarp-dev-tools-tests/repo-explorer-plugin.render.cs`: 11/11 passed.
- `dotnet run --file tests/timewarp-dev-tools-tests/state-plugin.render.cs`: 4/4 passed.
- `./bin/dev pack`: packed set verified with Abstractions, Hosting, RepoExplorer, Shell, State. No host package.
- `./bin/dev deps check`: not run, because no package reference changed.
- Screenshots: none. The diff touches no `.razor`, `.css`, `.ts`, or `.js` file, and the repo has no `walkEvidence.globs`.
- Smoke (port 5290 was taken by Steven's master host, so each run set `Kestrel__Endpoints__Http__Url` to another port):
  - `./bin/dev run` from the root: plugins `['repo-explorer', 'about']`, and `/` mapped `timewarp-dev-tools.slnx` (7 projects, no `plugin-error`).
  - `./bin/dev run fixtures/repo-explorer/sample-repository` from `tests/`: `/` mapped `sample-repository.slnx` (2 projects).
  - The same fixture as an absolute path from `source/`: same map.
  - `./bin/dev run /nonexistent-repo-011`: `Error: repository path not found`, exit 1.

### How to validate

Smoke:
1. `./bin/dev run` from the repo root, then open http://localhost:5290.
   Expect: the output prints `Repo Explorer: <repo root>` under the URL, and `/` shows the Repo Explorer map of `timewarp-dev-tools.slnx`, with Repo Explorer then About in the navigation.
2. `curl -s http://localhost:5290/_devtools/plugins`.
   Expect: plugin ids `repo-explorer`, then `about`.
3. From `tests/`, run `../bin/dev run fixtures/repo-explorer/sample-repository` (restore the fixture first with `dotnet restore tests/fixtures/repo-explorer/sample-repository/sample-repository.slnx`).
   Expect: `/` maps `sample-repository.slnx`.
4. `dotnet run --project source/timewarp-dev-tools-host` with no `RepoExplorer__RepositoryRoot` set.
   Expect: `/` shows "No repository is configured." and no plugin error panel, and `/about` lists both plugins.
5. `./bin/dev pack`.
   Expect: no `TimeWarp.DevTools.Host` package.

Tests: `standalone-host.browser.cs`, `repo-explorer-plugin.render.cs`, and `state-plugin.render.cs` pass, each run alone with `dotnet run --file`.

### Review

- Round 1 (effort 2, roster general): no findings. The implementer restatement matches the original task.
- Final counts: bug 0, suggestion 0, nit 0, 0 open, 0 wontfix.
- Disposition: **clean**. Framework [review/review-framework.md](review/review-framework.md), ledger [review/round-1/merged.md](review/round-1/merged.md), disposition [review/disposition.md](review/disposition.md).

## Session

- Created: b65fc23f-b8b9-40a1-9c9e-f246f9e62cb6 (2026-12-11)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 1de87712-9301-4dbb-a8e3-123b4cf27138, max-turns 500, Done — 2026-12-11T06:31:08Z
- Review oracle: review by reviewer-grok (grok, vendor xAI, model Grok 4.7), session 01a263cc-6145-7253-9a7a-f4d47893cbfc, effort 2, roster general, turn cap 120, Done — 2026-12-11
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a263cc-6145-7253-9a7a-f4d47893cbfc, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-11T06:37:51Z

## Review

- Round 1: Done

## Notes

- Origin: Steven 2026-12-11 asked whether this repo could launch the Repo Explorer standalone, then said to file and launch it.
- Packaging the host as a tool that runs from any repository is not this task. Steven decides that after using it on a few repositories.
- `./bin/dev test` takes no file arguments. Run each test file with `dotnet run --file`, one after another.
