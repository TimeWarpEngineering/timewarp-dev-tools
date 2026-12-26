# Proposed architecture

- Written by: claude-opus-5-6 / 9c7d3f6c-1732-46bc-ae6b-22e2e2d3b7c6, 2026-12-26
- Compare with: `architecture.md` (observed and intended). T numbers refer to `recommendations.md`.

The dependencies between the packed projects stay as they are. The review found no cycle, no leaked dependency, and no broken
rule among them. The proposal adds one test project and changes who owns a loaded repository.

## Projects: proposed

Only the parts that change are shown, with their neighbors.

```mermaid
flowchart TD
  subgraph packed[Packed, edges unchanged]
    Explorer[TimeWarp.DevTools.RepoExplorer]
    Diagrams[TimeWarp.DevTools.Diagrams]
    Hosting[TimeWarp.DevTools.Hosting]
  end
  subgraph unpacked[Not packed]
    Tests[timewarp-dev-tools-tests]
    Support[Shared test project, new]
    DevCli[tools/dev-cli]
  end
  subgraph outside[Other packages]
    NuruDevCli[TimeWarp.Nuru.DevCli with ReleasePipeline]
    Yaml[YamlDotNet]
  end

  Diagrams --> Explorer
  Tests --> Support
  Support --> Explorer
  DevCli --> NuruDevCli
  Hosting --> Yaml
```

| Change | Task | Findings |
|--------|------|----------|
| New shared test project for the browser host, waits, page stand-ins, and repository loaders. It references Repo Explorer for the loader types | T2, T32 | RR-tests-01, RR-tests-02, RR-tests-03 |
| The release steps come from `TimeWarp.Nuru.DevCli`. The reference exists today; the version changes, and the local copy goes | T30 | RR-delivery-05 |
| The `YamlDotNet` reference moves from `Directory.Packages.props` into the Hosting project | T31 | RR-delivery-11 |
| The older State inspector leaves timewarp-state, so `TimeWarp.DevTools.State` is the only copy | T4 | RR-x-02 |

## Open repository: proposed

Today each plugin loads the solution itself, and neither tells its other tabs when a load ends. In the proposal, one owner in Repo
Explorer's `loading/` folder holds the loaded solution. Each plugin still chooses its own repository, as `diagrams-options.cs:6-9`
intends.

```mermaid
flowchart TD
  Owner[Shared load owner, new, in Repo Explorer]
  ExplorerChoice[RepositoryExplorer: its own chosen repository]
  DiagramsChoice[DiagramWorkspace: its own chosen repository]
  ExplorerTabs[Repo Explorer tabs]
  DiagramsTabs[Diagrams tabs]

  ExplorerChoice -->|asks for a load| Owner
  DiagramsChoice -->|asks for a load| Owner
  ExplorerChoice -->|load ended, new event| ExplorerTabs
  DiagramsChoice -->|load ended, new event| DiagramsTabs
```

- **The owner** manages the solution's lifetime and drops it on Open or Reload. Two plugins on the same repository then share one
  design-time build (T21, RR-diagrams-08).
- **The event** is raised for every load that ends, including a failed one, and each plugin has its own (T17, RR-diagrams-03).
- **Different repositories** are allowed. Each page then names the other plugin's repository instead of silently dropping its links
  (T22, RR-x-01).

## Rules

- Rules I1 to I8 in `architecture.md` stay as they are. T32 checks I1, I2, I4, I6, and I8, and the standalone host's allowed
  plugins, in one test with a table of allowed directions (RR-tests-05).
- The shared load owner adds no edge, because Diagrams already references Repo Explorer.
- The shared test project is never packed, and no packed project may reference it. Add that direction to the same table.
- The three evidence gaps in `architecture.md` remain open. No task depends on them.

Status: complete
