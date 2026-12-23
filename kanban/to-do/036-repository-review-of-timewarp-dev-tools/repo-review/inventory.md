# Inventory

Source checkout: `/home/steve/worktrees/github.com/TimeWarpEngineering/timewarp-dev-tools/master`,
branch `master`, clean. Snapshot identity is in `scope.md`. The checkout's `HEAD` is two
commits past the reviewed revision, and the only difference is this host task's `task.md`, which the
identity excludes.

No build, test, or audit was run. Paths are relative to the source checkout, and `P` stands for
`source/timewarp-dev-tools`.

## Projects and packages

All product projects target `net11.0` with nullable and warnings as errors
(`source/Directory.Build.props:6-11`) and share one version, `1.0.0-beta.9`
(`source/Directory.Build.props:24`). Versions are pinned centrally in `Directory.Packages.props`.

| Project | Package id | Packed | Files | Lines | Responsibility (Purpose regions) |
|---------|------------|--------|-------|-------|----------------------------------|
| `P-abstractions` | `TimeWarp.DevTools.Abstractions` | yes | 11 | 291 | The plugin contract, the build-time builder, the registry view, and related-link contributors |
| `P-shell` | `TimeWarp.DevTools.Shell` | yes | 35 | 989 | Blazor Server chrome, plugin navigation and routing, error boundary, theme, About plugin |
| `P-hosting` | `TimeWarp.DevTools.Hosting` | yes | 4 | 126 | Aspire AppHost extension, run mode only |
| `P-state` | `TimeWarp.DevTools.State` | yes | 65 | 4,552 | State inspector plugin and its ingest endpoints |
| `P-repo-explorer` | `TimeWarp.DevTools.RepoExplorer` | yes | 71 | 8,375 | Roslyn map of one local repository, with its page |
| `P-diagrams` | `TimeWarp.DevTools.Diagrams` | yes | 50 | 4,340 | Diagram viewport, live reload, and the provider contract |
| `P-host` | none | no | 4 | 92 | Standalone host: shell, Repo Explorer, About |
| `tests/timewarp-dev-tools-tests` | none | no | 57 | 15,280 | Collection project; each `.cs` file is also a runfile |
| `tests/timewarp-dev-tools-diagrams-test-host` | none | no | 3 | | Host for the Diagrams browser tests |
| `tests/timewarp-dev-tools-diagrams-test-providers` | none | no | 7 | | Fake diagram readers |
| `tools/dev-cli` | none | no | 12 | 1,320 | Dev CLI runfile (`dev.cs` plus included endpoints) |

Solution: `timewarp-dev-tools.slnx` lists the seven source and three test projects. The dev CLI is
a runfile and is outside it. The three fixture trees under `tests/fixtures/` hold their own
solutions and projects as test input; they are not part of the product.

There are no non-.NET manifests, no `nuget.config`, and no `samples/` folder. `global.json` only
selects the Microsoft Testing Platform runner; it pins no SDK.

## Ownership

| Responsibility | Owner |
|----------------|-------|
| Plugin id rule, lifecycle hooks, builder interface | `P-abstractions` |
| Plugin validation, order, freezing the registry | `P-shell/dev-tools-builder.cs`, `dev-tools-plugin-registry.cs` |
| Host entry points `AddTimeWarpDevTools`, `MapTimeWarpDevTools` | `P-shell/dev-tools-application-extensions.cs` |
| Ingest, its CORS policy, and the shared log and manifest store | `P-state` root files |
| Inspector page state and view | `P-state/features/inspector/`, `components/` |
| Which repository is mapped, and its one shared load | `P-repo-explorer/repository-explorer.cs` (singleton) |
| Solution loading seam | `P-repo-explorer/loading/i-repository-loader.cs` |
| Slice, route, and test-project rules; deep links | `P-repo-explorer/map/` |
| Which repository is drawn, its load, and the file watcher | `P-diagrams/catalog/diagram-workspace.cs` (singleton) |
| Provider contract for diagram readers | `P-diagrams/reading/` |
| Mediator generator for the whole graph | The host project, not the libraries (`assembly-attributes.cs` and `assembly-marker.cs` Design regions) |

## Public surface

- **Plugin contract** (`P-abstractions`): `DevToolsPlugin`, `DevToolsPluginId`,
  `DevToolsPluginContext`, `IDevToolsBuilder`, `DevToolsBuilderExtensions`,
  `IDevToolsPluginRegistry`, `IRelatedLinkContributor`, `RelatedLinkRequest`, `RelatedNodeKind`,
  `RelatedLink`.
- **Provider contract** (`P-diagrams`): `IDiagramModelReader`, `ISolutionDiagramReader`,
  `ModelReading`, `SourceFile`, `SolutionFile`, `DiagramKind`, `DiagramDiagnostic`,
  `DiagramReferences`, `DiagramsServiceCollectionExtensions`.
- **Host registration:** `AddTimeWarpDevTools`, `MapTimeWarpDevTools`, `AddRepoExplorer`,
  `AddDiagrams`, `AddStatePlugin`, and the two Aspire overloads of `AddTimeWarpDevTools`.
- **Everything else public:** the state classes with their nested action sets, and most catalog,
  map, and view types, are public too. The repo has no `InternalsVisibleTo`.
- **HTTP:** pages `/`, `/{PluginId}`, `/{PluginId}/{*SubPath:nonfile}`
  (`P-shell/components/DevToolsPage.razor:2-4`); the About JSON endpoint at
  `/_devtools/plugins` (`P-shell/plugins/about/about-plugin.cs:38`);
  `POST /ingest/spans` (`P-state/span-ingest-endpoint.cs:31`); `POST /ingest/manifest`
  (`P-state/manifest-ingest-endpoint.cs:33`).
- **Dev CLI routes in this repo:** `build`, `pack`, `run`, `test`, `verify-samples`, `workflow`
  (`tools/dev-cli/endpoints/`). `clean`, `self-install`, `check-version`, and `release` come from
  `TimeWarp.Nuru.DevCli` (`tools/dev-cli/dev.cs`, Design).
- **Build asset a consumer imports:** `P-shell/buildTransitive/TimeWarp.DevTools.Shell.props`.

## Templates, generators, analyzers

- The repository ships no template, source generator, or analyzer.
- It consumes `TimeWarp.SourceGenerators`, `TimeWarp.Build.Tasks`, and
  `Microsoft.CodeAnalysis.BannedApiAnalyzers` in every project (`Directory.Build.props:5,8`).
- `TimeWarp.Mediator.Generators` runs only in hosts and tests. The emitted mediator code was not
  read, because nothing was built for this review.

## Tests

56 Jaribu runfiles hold 395 `public static async Task` methods, a count by text match. Files by name:

| Area | Files covering it |
|------|-------------------|
| Contract and shell | `dev-tools-*.cs`, `plugin-host.error-boundary.cs`, `standalone-host.browser.cs` |
| Hosting | `timewarp-dev-tools-hosting.add-timewarp-dev-tools.cs` |
| State | `action-log-list.*`, `inspector-*`, `manifest-ingest-endpoint.cs`, `span-ingest-endpoint.cs`, `state-*`, `store-*`, `dev-tools-ingest-cors.cs` |
| Repo Explorer | `repo-explorer-*`, `repo-explorer.references.cs`, `repository-explorer.*`, `node-route.match.cs`, `slice-rule.assign.cs`, `test-project-rule.classify.cs`, `folder-browser.list.cs` |
| Diagrams | `diagram-*`, `diagrams-*` |
| Dev CLI | none found |

Ten files drive a real browser with Playwright. They have no `#:project` line because they start a
host as a process.

## Leads for boundary reviewers

Observations made while listing files. They are not findings and carry no id; the owning reviewer
confirms or drops each one.

| Boundary | Lead |
|----------|------|
| `delivery` | Five `oracle-ci-fix-*.prompt.md` files and `read-oracle-logs.txt` are tracked at the root. They look like leftovers from automated walks |
| `delivery` | `tools/dev-cli/source/Directory.Build.props` is the only file in its folder, holds a second `<Version>` of `1.0.0-beta.5`, and no reference to it was found |
| `delivery` | `verify-samples` prints "Samples verified successfully!" without checking anything (`tools/dev-cli/endpoints/verify-samples-command.cs:24-26`) |
| `delivery` | `Directory.Packages.props:28-30` adds a `PackageReference` for one project by name, away from that project's file |
| `diagrams`, `explorer-core` | `DiagramWorkspace` and `RepositoryExplorer` are described as "the same shape": first repository, one shared load, last Open wins. Check for duplicated logic |
| `diagrams`, `explorer-ui` | Both pages carry their own open, browse, close, reload, and start-loading action sets |
| `explorer-ui` | `RepoExplorerDetail.razor` is 651 lines. `source-file-line-cap` covers C#, Markdown, JS, and TS by its description, so check whether Razor escapes it |
| `state`, `shell` | Their components have no Purpose region, while those of `diagrams` and `repo-explorer` do |
| `tests` | The two reference tests repeat the same restore-graph reader and `RepoRoot` helper |

Status: complete
