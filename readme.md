# timewarp-dev-tools

TimeWarp DevTools is a Blazor Server shell that hosts developer tools as plugins.
This repository owns the shell, the plugin contract, the Aspire hosting extension, a
standalone host, and the plugins that reference no domain. Emitters, adapters, and domain
viewers stay in the repository that owns the domain. This repository never references a
domain package (task 017).

## Where a plugin lives

Dependencies point one way: foundations (Pele, State, Mediator), then this platform, then the
domains (Ramani, Muundo, Taratibu, ganda, apps). A domain references
`TimeWarp.DevTools.Abstractions` and owns its DevTools viewer or provider; this repository
references no domain. [Writing a plugin](documentation/writing-a-plugin.md#1-choose-the-repository-then-reference-the-contract)
has the full rule.

- **Foundation viewer.** The State inspector viewer (`TimeWarp.DevTools.State`, task 007) lives here.
  It references `TimeWarp.DevTools.Abstractions`, `TimeWarp.State`, `TimeWarp.State.Blazor`,
  and `TimeWarp.State.DevTools.Export` as packages. `timewarp-state` does not reference this
  repository. The Repo Explorer (task 003) lives here because it reads only the repository on
  disk.
- **Emitter.** `TimeWarp.State.DevTools.Export` and `TimeWarp.State.DevTools.Wasm` stay in
  `timewarp-state`. They post `POST /ingest/spans` and `POST /ingest/manifest`. The JSON
  types live in the Export package. Both envelopes carry an integer `SchemaVersion`
  (timewarp-state task 176). The viewer accepts the current version and the previous one,
  ignores fields it does not know, and treats a missing `SchemaVersion` as version 1. Span
  tag names are the public constants on `InspectorCapture` in that package.
- **Domain plugin.** The ganda board plugin stays in `timewarp-ganda`. The Taratibu run graph
  stays in `timewarp-taratibu`.
- **Provider.** Diagrams keeps the generic viewport here. Each domain ships the provider that
  reads and draws its models: Ramani in `timewarp-ramani` (task 049 there), the Muundo package
  diagram in `timewarp-muundo` (task 014 there).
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
| `TimeWarp.DevTools.Diagrams` | Diagrams plugin: a one-way, live-reloading pan/zoom viewport for a local repository's diagrams, and the provider contract (`IDiagramModelReader`, `ISolutionDiagramReader`). It references no domain; domain provider packages register the readers that draw. |

`source/timewarp-dev-tools-host` is the standalone host. It is not packed.

## Run the standalone host

```bash
./bin/dev run                      # map this repository
./bin/dev run ../timewarp-nuru     # map another repository
```

It builds and starts the host in the foreground, from any directory in the repo, and stops on
Ctrl+C. The host listens on http://localhost:5290 and shows the Repo Explorer, then About; `/`
opens the Repo Explorer. The optional path names the repository the Repo Explorer maps. A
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

The standalone host bundles only plugins with no domain dependency, so it does not show
Diagrams. To see a repository's Ramani models and package diagram, run timewarp-ganda's DevTools
host, which composes Diagrams with the Ramani and Muundo providers (timewarp-ganda task 837):

```bash
dotnet run --project source/timewarp-ganda-dev-tools-host   # from a timewarp-ganda checkout
```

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
