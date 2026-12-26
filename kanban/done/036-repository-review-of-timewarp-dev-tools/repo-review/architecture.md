# Architecture

Observed and intended only. A proposed diagram belongs to the recommendations phase. `P` stands for
`source/timewarp-dev-tools`; paths are relative to the source checkout.

## Observed

```mermaid
flowchart TD
  subgraph product[Packed]
    Shell[TimeWarp.DevTools.Shell]
    State[TimeWarp.DevTools.State]
    Explorer[TimeWarp.DevTools.RepoExplorer]
    Diagrams[TimeWarp.DevTools.Diagrams]
    Abstractions[TimeWarp.DevTools.Abstractions]
    Hosting[TimeWarp.DevTools.Hosting]
  end
  subgraph unpacked[Not packed]
    Host[Standalone host]
    DevCli[tools/dev-cli]
    TestProviders[Diagrams test providers]
    TestHost[Diagrams test host]
    Tests[timewarp-dev-tools-tests]
  end
  subgraph siblings[Sibling packages]
    TwState[TimeWarp.State and State.Blazor]
    Export[TimeWarp.State.DevTools.Export]
    Mediator[TimeWarp.Mediator]
    Generators[TimeWarp.Mediator.Generators]
    Cli[Nuru, Nuru.DevCli, Amuru, Amuru.Tools, Terminal]
    Jaribu[Jaribu, Amuru, Amuru.Tools]
  end
  subgraph exposed[Third party in public signatures]
    Roslyn[Microsoft.CodeAnalysis]
    Fluent[FluentUI components]
    Aspire[Aspire.Hosting and Hosting.Dotnet]
  end

  Shell --> Abstractions
  State --> Abstractions
  Explorer --> Abstractions
  Diagrams --> Abstractions
  Diagrams --> Explorer
  Host --> Shell
  Host --> Explorer
  Shell --> TwState
  State --> TwState
  Explorer --> TwState
  Diagrams --> TwState
  Shell --> Mediator
  State --> Mediator
  Explorer --> Mediator
  Diagrams --> Mediator
  State --> Export
  Host --> Mediator
  Host --> Generators
  Shell --> Fluent
  Explorer --> Roslyn
  Diagrams --> Roslyn
  Hosting --> Aspire
  DevCli --> Cli
  TestProviders --> Diagrams
  TestHost --> TestProviders
  TestHost --> Diagrams
  TestHost --> Explorer
  TestHost --> Shell
  TestHost --> Mediator
  TestHost --> Generators
  Tests --> product
  Tests --> TestProviders
  Tests --> Mediator
  Tests --> Generators
  Tests --> Jaribu
```

### Edges

| From | To | Source |
|------|----|--------|
| Shell | Abstractions | `P-shell/timewarp-dev-tools-shell.csproj:25` |
| Shell | FluentUI components, Icons | same file, `:17`, `:18` |
| Shell | Mediator, State, State.Blazor | same file, `:19`, `:20`, `:21` |
| State | Abstractions | `P-state/timewarp-dev-tools-state.csproj:17` |
| State | Mediator, State, State.Blazor, Export | same file, `:22`, `:23`, `:24`, `:25` |
| RepoExplorer | Abstractions | `P-repo-explorer/timewarp-dev-tools-repo-explorer.csproj:17` |
| RepoExplorer | Roslyn CSharp.Workspaces, Workspaces.MSBuild | same file, `:21`, `:28` |
| RepoExplorer | Mediator, State, State.Blazor | same file, `:23`, `:24`, `:25` |
| Diagrams | Abstractions, RepoExplorer | `P-diagrams/timewarp-dev-tools-diagrams.csproj:17`, `:20` |
| Diagrams | Roslyn CSharp.Workspaces | same file, `:24` |
| Diagrams | Mediator, State, State.Blazor | same file, `:26`, `:27`, `:28` |
| Hosting | Aspire.Hosting, Aspire.Hosting.Dotnet | `P-hosting/timewarp-dev-tools-hosting.csproj:13`, `:14` |
| Host | Mediator, Mediator.Generators | `P-host/timewarp-dev-tools-host.csproj:15`, `:16` |
| Host | Shell, RepoExplorer | same file, `:20`, `:21` |
| Dev CLI | Nuru, Nuru.DevCli, Amuru, Amuru.Tools, Terminal | `tools/dev-cli/Directory.Build.props:34`, `:35`, `:36`, `:38`, `:39` |
| Test providers | Diagrams | `tests/timewarp-dev-tools-diagrams-test-providers/timewarp-dev-tools-diagrams-test-providers.csproj:17` |
| Test host | Mediator, Mediator.Generators | `tests/timewarp-dev-tools-diagrams-test-host/timewarp-dev-tools-diagrams-test-host.csproj:18`, `:19` |
| Test host | Shell, RepoExplorer, Diagrams, test providers | same file, `:23` to `:26` |
| Tests | Jaribu, Jaribu.TestingPlatform | `tests/timewarp-dev-tools-tests/timewarp-dev-tools-tests.csproj:26`, `:27` |
| Tests | Amuru, Amuru.Tools, Mediator, Mediator.Generators | same file, `:33` to `:36` |
| Tests | the six packed projects, test providers | same file, `:40` to `:46` |

- The runfile `#:project` lines in `tests/timewarp-dev-tools-tests/*.cs` name the same projects as
  the collection project and add no new target.
- Every project also gets the build-only packages `TimeWarp.SourceGenerators` and
  `TimeWarp.Build.Tasks` (`Directory.Build.props:8`, `PrivateAssets="all"`). They are left off the
  diagram.
- There is no `InternalsVisibleTo`.
- Hosting has one more third-party reference, `YamlDotNet`, set in `Directory.Packages.props:28-30`.
  It is a version override for an advisory, and no public signature uses it.

### Structure checks

- **Cycles:** none among the observed edges.
- **Transitive leaks:** none found. Public signatures expose Roslyn types
  (`P-repo-explorer/loading/repository-load.cs:28`, `P-diagrams/reading/source-file.cs:31`),
  FluentUI's `ThemeMode` (`P-shell/features/shell/shell-state.cs:14`), Export's `StateManifest`
  (`P-state/inspector-manifest.cs:33`), Repo Explorer types (Diagrams), and Aspire types
  (`P-hosting/add-timewarp-dev-tools.cs:36`). Each project references those packages directly and
  without `PrivateAssets="all"`, so a consumer receives them. This comes from a text search of
  public signatures and the manifests, not from inspecting packed output.

## Intended

| # | Rule, in checkable form | Intent source | Holds today | Machine check |
|---|-------------------------|---------------|-------------|---------------|
| I1 | `Abstractions` must not reference any `TimeWarp.*` assembly, nor restore `TimeWarp.State*` or `TimeWarp.DevTools*` | `tests/timewarp-dev-tools-tests/dev-tools-contract.references.cs:33-52` | yes | existing: that test |
| I2 | `RepoExplorer` must not reference `Shell`, an HTTP client, or an AI package | `tests/timewarp-dev-tools-tests/repo-explorer.references.cs:30-82` | yes | existing: that test |
| I3 | `RepoExplorer` must not reference `Diagrams`; links flow through `IRelatedLinkContributor` | `P-diagrams/diagrams-related-link-contributor.cs`, Design; `P-abstractions/i-related-link-contributor.cs`, Purpose | yes | existing in effect: `Diagrams` already references `RepoExplorer`, so the reverse project reference would be a cycle |
| I4 | No project here references a domain package (Ramani, Muundo, Taratibu, ganda) | `P-diagrams/diagrams-plugin.cs`, `P-host/program.cs`, and `tests/timewarp-dev-tools-tests/diagram-catalog.build.cs`, Design; task 017 `rfc/rfc.md`, Resolution, decisions 1A and 2E | yes | proposed: a `PackageConformance.Check` test over the observed edges |
| I5 | The standalone host bundles only plugins with no domain dependency | `P-host/program.cs`, Design; task 017 decision 5A | yes | partial: `standalone-host.browser.cs:135` checks the plugin list, not the package graph |
| I6 | Plugin libraries and the shell must not reference `TimeWarp.Mediator.Generators`; the host does | `assembly-attributes.cs` in Shell, RepoExplorer, and Diagrams, and `P-state/assembly-marker.cs`, Design | yes | proposed |
| I7 | `State` must not reference `TimeWarp.State.Telemetry` | `P-state/assembly-marker.cs`, Design | yes | existing: `inspector-state.loop.cs`, `PluginAssembly_Should_RegisterInspectorStateWithoutTelemetry` |
| I8 | A plugin's registration extension does not need the shell | `P-abstractions/i-dev-tools-builder.cs`, Design; the same note in the State and Diagrams builder extensions | yes | partial: I2 covers `RepoExplorer` only; proposed for `State` and `Diagrams` |

No observed edge breaks an intended rule.

`Diagrams -> RepoExplorer` is deliberate: the project file (`:18-20`) and the Design regions of
`diagram-catalog-builder.cs` and `diagram-type-link.cs` state the reuse of its loader, folder
browser, and map.

`ganda repo audit --list-checks`, read on 2026-12-23, lists no dependency-direction check.

### Evidence gaps

| Question | Sources checked | Where the rule would live |
|----------|-----------------|---------------------------|
| May `Shell` reference a plugin other than its own About? | Shell project file and Design regions, `dev-tools-application-extensions.cs`, the reference tests | A Design region on the shell's entry points, plus the test proposed for I4 |
| May `Hosting` reference any DevTools project? It references none today | `P-hosting/add-timewarp-dev-tools.cs`, Design; its project file | A Design region there |
| Is `RepoExplorer`'s public surface a supported library for other plugins, or public only for `Diagrams`? | Design regions in `loading/`, `browsing/`, and `map/` | A Design region on `IRepositoryLoader`, or splitting out the shared part |

## Documentation compared

Read last, and only for dependency claims. The "Where a plugin lives" section of `readme.md`, the
layer section of `documentation/writing-a-plugin.md`, and the abstractions package readme agree with
the observed edges and with I1, I4, and I5. No architectural drift was found in those passages. The
rest of the documentation is unverified and belongs to the `delivery` boundary and to each package's
own boundary.

Status: complete
