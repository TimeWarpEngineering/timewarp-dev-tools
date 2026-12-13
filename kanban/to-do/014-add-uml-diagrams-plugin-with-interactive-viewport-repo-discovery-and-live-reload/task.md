# Add UML Diagrams plugin with interactive viewport, repo discovery, and live reload

## Description

TimeWarp already models UML diagrams in fluent C# (`TimeWarp.Ramani.*`), observes solution package graphs (`TimeWarp.Muundo.*`), and renders them to SVG (`TimeWarp.Pele`, `TimeWarp.Ramani.Blazor`), but `timewarp-dev-tools` has no way to view them conveniently during development.

Add a new `TimeWarp.DevTools.Diagrams` plugin (`Id => "diagrams"`, `DisplayName => "Diagrams"`) and register it in `source/timewarp-dev-tools-host/` alongside `RepoExplorer`. Designed for an agentic workflow, it is a **one-way reactive viewer** (no embedded code editor and no embedded chat box): when an agent or IDE edits a `.cs` model file on disk, DevTools automatically re-reads the file, updates the rendered Pele SVG in an interactive viewport, and displays the read-only C# source and diagnostics alongside it.

## Requirements

### Plugin and Host Wiring

- New Razor Class Library `source/timewarp-dev-tools-diagrams/` (`TimeWarp.DevTools.Diagrams`), added to `timewarp-dev-tools.slnx`, referencing `TimeWarp.DevTools.Abstractions`, `TimeWarp.State`, `TimeWarp.State.Blazor`, `TimeWarp.Mediator`, `TimeWarp.Pele`, `TimeWarp.Ramani.*`, `TimeWarp.Muundo`, and `TimeWarp.Muundo.Pele` (all published on `nuget.org`).
- Implement `DiagramsPlugin : DevToolsPlugin` (`Id => "diagrams"`, `DisplayName => "Diagrams"`, appropriate FluentUI icon, `AddDiagrams(this IDevToolsBuilder)` helper) and register it in `source/timewarp-dev-tools-host/program.cs`.
- Opt into the host mediator with `[assembly: MediatorAssembly]` and `[assembly: MediatorScope(typeof(ClientPipeline))]`; keep all page interactions as `TimeWarp.State` actions.
- Keep `TimeWarp.DevTools.Abstractions` free of any new dependencies.
- Localhost only; make no outbound network calls.

### Repository Chooser and Diagram Discovery

- Reuse the repository selection experience from `RepoExplorer` (configured root path, editable path input, and server-side folder browser marking `.slnx` folders; in-memory choice for the running host).
- Load the repository's `.slnx` via Roslyn `MSBuildWorkspace` without compiling to disk or executing target code.
- Discover and list diagrams in a sidebar grouped by kind:
  - **Observed Package Diagram** (via `TimeWarp.Muundo` + `TimeWarp.Muundo.Pele`) — available for any `.slnx` repository.
  - **Ramani UML models** discovered statically from C# syntax/semantic models:
    - **State Machines** (`Machine.Named<,>(...)...Build()`), rendered via `TimeWarp.Ramani.Pele`.
    - **Class Models** (`ClassModel.Named(...)...Build()`), rendered via `TimeWarp.Ramani.Classes.Pele`.
    - Wire cleanly so **Use Cases**, **Interactions (Sequence)**, **Object**, and **Declared Package** models plug into the same registry as their static readers and Pele adapters land (see `timewarp-ramani` task `048`).
- Show a clear empty state when a repository has no Ramani models (while still displaying the Observed Package Diagram).

### Interactive SVG Viewport

- Render Pele's `RenderResult` inside a reusable `DiagramViewport` component supporting:
  - Mouse-wheel zoom (zoom toward cursor or center), zoom in/out buttons, **Fit**, and **100% / Reset**.
  - Click-and-drag panning.
  - **Preserve pan/zoom state across live reloads** when the currently selected diagram updates.
- Sync Pele's `--pele-*` CSS custom properties with DevTools' active light/dark theme (`body[data-theme]` in `devtools-tokens.css`).
- Export toolbar:
  - **Copy SVG** (raw SVG markup to clipboard).
  - **Download `.svg`**.
  - **Download `.png`** (client-side `<canvas>` rasterization of the rendered SVG).
  - **Copy Mermaid** when a Mermaid emitter exists for the selected diagram kind (e.g., state machines).

### One-Way Reactive Reload, Source Pane, and Agent Copy Helper

- **Live reload:** watch `.cs` files in the opened repository with a debounced `FileSystemWatcher` (disposed cleanly when switching repositories or shutting down). When a watched file changes, re-read the affected model(s) and push the updated diagram over the Blazor Server circuit.
- **Graceful error retention:** if a live edit produces a syntax, Roslyn, or Ramani validation error, keep the **last good SVG visible (dimmed)** beneath a clear diagnostics banner rather than clearing the viewport.
- **Toggleable read-only C# source & diagnostics pane:** show the selected model's `.cs` source with line numbers, relative path, validation diagnostics, and a **Copy source** button.
- **Click-to-copy element reference:** clicking a diagram element or diagnostic copies a compact reference (e.g., `path/to/File.cs:42 — ElementName`) for pasting directly into an agent session.
- **Explicitly out of scope:** no Monaco or in-browser code editor, no embedded LLM/chat box, and no free-form drag-and-drop diagram layout editing.

### Tests and Verification

- Add Jaribu runfile tests in `tests/timewarp-dev-tools-tests/` using local fixture repositories:
  - Static discovery and rendering of fixture State Machine, Class Model, and Observed Package Diagram.
  - bUnit render tests for `DiagramsPlugin` / `DiagramsPage` (empty state, selection, source pane toggle, error retention).
  - Playwright browser test against the standalone host verifying dark/light theme rendering, pan/zoom controls, live reload when a fixture `.cs` file is modified on disk (with pan/zoom preserved), and graceful dimmed fallback on an invalid edit.
- Keep existing `RepoExplorer`, `State`, and ingest CORS tests green.
- Do not bump the repo version and do not cut a release.

## Acceptance criteria

- [ ] `TimeWarp.DevTools.Diagrams` builds, packs cleanly, and is registered in `source/timewarp-dev-tools-host/`.
- [ ] Opening a `.slnx` repository lists its Observed Package Diagram and any discovered Ramani State Machine and Class models grouped by kind.
- [ ] The viewport supports wheel zoom, drag pan, Fit, and Reset, syncs with both dark and light themes, and exports SVG, PNG, and (where supported) Mermaid text.
- [ ] Editing a watched fixture `.cs` file updates the rendered diagram and read-only source pane automatically while preserving pan/zoom; introducing a syntax/validation error keeps the last good SVG dimmed beneath the diagnostics banner.
- [ ] Clicking a diagram element or diagnostic copies a `file:line` reference.
- [ ] `./bin/dev build` and the new + existing Jaribu runfile tests pass.

## Checklist

- [ ] Scaffold `source/timewarp-dev-tools-diagrams/` (`DiagramsPlugin`, state, and host registration)
- [ ] Implement reusable `DiagramViewport` (pan/zoom/fit/reset, theme tokens, SVG/PNG/Mermaid export)
- [ ] Implement `.slnx` discovery for Observed Package Diagrams (`Muundo.Pele`) and static Ramani models (State, Class)
- [ ] Implement debounced `FileSystemWatcher` live reload with pan/zoom preservation and dimmed last-good fallback on error
- [ ] Add toggleable read-only C# source + diagnostics pane and click-to-copy element references
- [ ] Add Jaribu unit, bUnit, and Playwright tests plus plugin readme

## Session

- Created: 3621075 (2026-12-13)

## Notes

- Origin: Steven 2026-12-14 — requested a convenient way to view Ramani/Pele UML diagrams in DevTools, choosing a one-way reactive companion (no Monaco editor, no embedded chat box) over an in-browser editor.
- Companion task: `timewarp-ramani` task `048` adds `ObjectDiagram.razor`, `TimeWarp.Ramani.Packages.Pele` + `PackageDiagram.razor`, and static Roslyn chain readers for Use Cases, Interactions, and Packages so all 6 UML diagram kinds can be discovered and live-reloaded without compiling target code.
- Remember the Development ingest CORS host test lesson from task `012`: any test host using the collection assembly's generated mediator must register the plugin's services if handlers depend on them.
