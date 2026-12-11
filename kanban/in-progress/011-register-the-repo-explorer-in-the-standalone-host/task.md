# Register the Repo Explorer in the standalone host

## Description

The Repo Explorer plugin (task 003) reads a local repository and needs no running app and no AppHost. Today only test hosts register it, so nobody can open it. The standalone host in `source/timewarp-dev-tools-host` exists so DevTools can run on its own, and it shows only the About plugin.

Register the Repo Explorer in that host and let `./bin/dev run` say which repository to map. With no path, it maps this repository.

The host stays unpacked. Task 005 decided this repository publishes no default host package, and this task does not change that. The State plugin is not added here: it needs an app that posts to it.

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

- [ ] `./bin/dev run` starts the host and `/` renders the Repo Explorer map of this repository.
- [ ] `./bin/dev run <path>` maps the repository at that path, absolute or relative.
- [ ] `GET /_devtools/plugins` lists `repo-explorer` then `about`.
- [ ] The host started with no configured path renders the missing-path message, not `data-qa="plugin-error"`.
- [ ] `./bin/dev pack` output has no host package.
- [ ] `./bin/dev build` is green and the standalone host, repo explorer, and state plugin runfiles are green.

## Checklist

- [ ] Host references the plugin and calls `AddRepoExplorer()`
- [ ] `dev run` path parameter and default
- [ ] Tests and comments updated
- [ ] Readme and route description updated

## Session

- Created: b65fc23f-b8b9-40a1-9c9e-f246f9e62cb6 (2026-12-11)

## Notes

- Origin: Steven 2026-12-11 asked whether this repo could launch the Repo Explorer standalone, then said to file and launch it.
- Packaging the host as a tool that runs from any repository is not this task. Steven decides that after using it on a few repositories.
- `./bin/dev test` takes no file arguments. Run each test file with `dotnet run --file`, one after another.
