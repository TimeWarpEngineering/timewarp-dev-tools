# timewarp-dev-tools

TimeWarp DevTools is a Blazor Server shell that hosts developer tools as plugins.
This repository owns the shell, the plugin contract, the Aspire hosting extension, a
standalone host, and viewer plugins whose inputs are published. Emitters stay in the
repository that produces the data. A plugin that needs a project reference or a
non-public type stays in its domain repository.

## Where a plugin lives

- **Viewer.** The State inspector viewer (`TimeWarp.DevTools.State`, task 007) lives here.
  It references `TimeWarp.DevTools.Abstractions`, `TimeWarp.State`, `TimeWarp.State.Blazor`,
  and `TimeWarp.State.DevTools.Export` as packages. `timewarp-state` does not reference this
  repository. The Repo Explorer (task 003) lives here because a C# solution map has no other
  domain repository.
- **Emitter.** `TimeWarp.State.DevTools.Export` and `TimeWarp.State.DevTools.Wasm` stay in
  `timewarp-state`. They post `POST /ingest/spans` and `POST /ingest/manifest`. The JSON
  types live in the Export package. Both envelopes carry an integer `SchemaVersion`
  (timewarp-state task 176). The viewer accepts the current version and the previous one,
  ignores fields it does not know, and treats a missing `SchemaVersion` as version 1. Span
  tag names are the public constants on `InspectorCapture` in that package.
- **Domain plugin.** The ganda board plugin stays in `timewarp-ganda`.
- **Contract.** `TimeWarp.DevTools.Abstractions` does not reference `TimeWarp.State`. The
  shell uses `TimeWarp.State` for its own chrome state (`ShellState`). That reference stays
  on the shell.

## Host

Each app owns a small host project and registers the plugins it wants with
`AddTimeWarpDevTools`. `TimeWarp.DevTools.Hosting` adds that project from an Aspire AppHost
(`AddTimeWarpDevTools<TProject>()`), in run mode only. This repository publishes no default
host package. timewarp-architecture task 595 adds the template's host. Task 422 in that
repository registers the run-graph plugin there. `TimeWarp.State.DevTools.App` and
`TimeWarp.State.DevTools.Hosting` stay until that template host composes
`TimeWarp.DevTools.State`.

## Packages

| Package | What it is |
|---|---|
| `TimeWarp.DevTools.Abstractions` | The plugin contract: `DevToolsPlugin`, `IDevToolsBuilder`, `DevToolsPluginContext`. No TimeWarp.State reference. |
| `TimeWarp.DevTools.Shell` | Razor class library: chrome, plugin navigation and routing, theme switch, per-plugin error panel, built-in About plugin. |
| `TimeWarp.DevTools.Hosting` | Aspire AppHost extension: `AddTimeWarpDevTools<TProject>()` adds a DevTools host in run mode only. |
| `TimeWarp.DevTools.State` | State inspector plugin: action log, state, diff, manifest, and `POST /ingest/spans` and `POST /ingest/manifest`. |
| `TimeWarp.DevTools.RepoExplorer` | Repo explorer plugin: opens the `.slnx` at a local repository root with Roslyn and maps its projects, slices, types and `[ApiRoute]` routes, each linked to its Mediator handler. |
| `TimeWarp.DevTools.Diagrams` | Diagrams plugin: a one-way, live-reloading viewer of a repository's observed package diagram (Muundo) and its Ramani state machines and class models, read statically with Roslyn and drawn with Pele in a pan/zoom viewport. |

`source/timewarp-dev-tools-host` is the standalone host. It is not packed.

## Run the standalone host

```bash
./bin/dev run                      # map this repository
./bin/dev run ../timewarp-nuru     # map another repository
```

It builds and starts the host in the foreground, from any directory in the repo, and stops on
Ctrl+C. The host listens on http://localhost:5290 and shows the Repo Explorer, Diagrams, then
About; `/` opens the Repo Explorer. The optional path names the repository the Repo Explorer maps
and the Diagrams page draws (`/diagrams`: its package diagram and Ramani models, redrawn live as
files change). A
relative path resolves against the directory you run the command from. With no path it maps this
repository. The command prints the URL and the repository it maps. The page's path box and
**Browse...** control switch to another repository while the host runs; the choice lasts until the
host stops.
`GET /_devtools/plugins` returns the registered plugins as JSON. No AppHost and no inspected app
are needed.

The path reaches the host as configuration key `RepoExplorer:RepositoryRoot` (environment
variable `RepoExplorer__RepositoryRoot`). Without the dev CLI, run the project directly from the
repo root and set that variable:

```bash
RepoExplorer__RepositoryRoot="$PWD" dotnet run --project source/timewarp-dev-tools-host
```

With no configured path the Repo Explorer page says no repository is configured, and About still
works.

## Write a plugin

See [documentation/writing-a-plugin.md](documentation/writing-a-plugin.md).

## Build and test

```bash
dotnet run --file tools/dev-cli/dev.cs -- self-install   # once
./bin/dev build
./bin/dev test
```

Every test file in `tests/timewarp-dev-tools-tests` also runs alone:
`dotnet run --file tests/timewarp-dev-tools-tests/<file>.cs`. The browser check
(`standalone-host.browser.cs`) installs Chromium for Playwright on first run.

DevTools is for development only. It has no authentication and binds to localhost by default.
