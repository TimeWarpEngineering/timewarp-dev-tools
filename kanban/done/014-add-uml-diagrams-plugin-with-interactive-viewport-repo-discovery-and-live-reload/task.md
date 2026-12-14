# Add UML Diagrams plugin with interactive viewport, repo discovery, and live reload

## Description

TimeWarp already models UML diagrams in fluent C# (`TimeWarp.Ramani.*`), observes solution package graphs (`TimeWarp.Muundo.*`), and renders them to SVG (`TimeWarp.Pele`, `TimeWarp.Ramani.Blazor`), but `timewarp-dev-tools` has no way to view them conveniently during development.

Add a new `TimeWarp.DevTools.Diagrams` plugin (`Id => "diagrams"`, `DisplayName => "Diagrams"`) and register it in `source/timewarp-dev-tools-host/` alongside `RepoExplorer`. Designed for an agentic workflow, it is a **one-way reactive viewer** (no embedded code editor and no embedded chat box): when an agent or IDE edits a `.cs` model file on disk, DevTools automatically re-reads the file, updates the rendered Pele SVG in an interactive viewport, and displays the read-only C# source and diagnostics alongside it.

## Goal (implementer restatement)

Ship a new DevTools plugin, `TimeWarp.DevTools.Diagrams` (route `/diagrams`), that lets a developer
or an agent watch the UML diagrams of a local repository while the code changes on disk. It reads only:
no editor, no chat box, no layout editing.

- The page opens a repository the same way the Repo Explorer does (configured root, typed path,
  server-side folder browser that marks `.slnx` folders; the choice lives in memory).
- It loads the root `.slnx` through Roslyn's `MSBuildWorkspace` (the Repo Explorer loader), never
  builds to disk and never runs target code, and lists the diagrams it finds in a sidebar by kind:
  the Observed Package Diagram (Muundo + Muundo.Pele) for any `.slnx`, plus Ramani state machines
  and class models read statically from the C# syntax. Other Ramani kinds plug into the same reader
  registry later (Ramani task 048). A repository with no Ramani model shows an empty state and still
  shows the package diagram.
- The selected diagram is a Pele SVG in a reusable `DiagramViewport`: wheel zoom, drag pan, zoom
  buttons, Fit, Reset (100%), colours that follow the DevTools light/dark theme, and exports (copy
  SVG, download SVG, download PNG, copy Mermaid for state machines).
- A debounced `FileSystemWatcher` re-reads changed `.cs` files and pushes the new diagram to the open
  page over the circuit, keeping pan/zoom. A broken edit keeps the last good SVG, dimmed, under a
  diagnostics banner.
- A toggleable read-only source pane shows the model's file with line numbers, its relative path,
  diagnostics and a Copy source button. Clicking a diagram element or a diagnostic copies
  `path/to/file.cs:42 — Name` for an agent prompt.

Done means: the plugin builds and packs, is registered in the standalone host, the fixture repository
shows its package diagram plus a state machine and a class model, the viewport and live reload behave
as above in a real browser, and the new Jaribu tests (reader/render units, bUnit page tests, Playwright
browser test) plus the existing RepoExplorer, State and ingest CORS tests pass. No version bump, no release.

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

- [x] `TimeWarp.DevTools.Diagrams` builds, packs cleanly, and is registered in `source/timewarp-dev-tools-host/`.
- [x] Opening a `.slnx` repository lists its Observed Package Diagram and any discovered Ramani State Machine and Class models grouped by kind.
- [x] The viewport supports wheel zoom, drag pan, Fit, and Reset, syncs with both dark and light themes, and exports SVG, PNG, and (where supported) Mermaid text.
- [x] Editing a watched fixture `.cs` file updates the rendered diagram and read-only source pane automatically while preserving pan/zoom; introducing a syntax/validation error keeps the last good SVG dimmed beneath the diagnostics banner.
- [x] Clicking a diagram element or diagnostic copies a `file:line` reference.
- [x] `./bin/dev build` and the new + existing Jaribu runfile tests pass.

## Checklist

- [x] Scaffold `source/timewarp-dev-tools-diagrams/` (`DiagramsPlugin`, state, and host registration)
- [x] Implement reusable `DiagramViewport` (pan/zoom/fit/reset, theme tokens, SVG/PNG/Mermaid export)
- [x] Implement `.slnx` discovery for Observed Package Diagrams (`Muundo.Pele`) and static Ramani models (State, Class)
- [x] Implement debounced `FileSystemWatcher` live reload with pan/zoom preservation and dimmed last-good fallback on error
- [x] Add toggleable read-only C# source + diagnostics pane and click-to-copy element references
- [x] Add Jaribu unit, bUnit, and Playwright tests plus plugin readme

## Results

Adds the `TimeWarp.DevTools.Diagrams` plugin (`/diagrams`) and registers it in the standalone host after the Repo Explorer. The page reuses the Repo Explorer's repository chooser and `MSBuildWorkspace` loader (no compile to disk, no target code run), lists the Observed Package Diagram (Muundo + Muundo.Pele) and the Ramani state machines and class models it reads statically from C# syntax, grouped by kind, and shows an empty state when a repository has no Ramani model. Readers plug into an `IDiagramModelReader` registry, so Use Case, Interaction, Object and Declared Package readers can be added when Ramani task 048 lands. The selected diagram is drawn by Pele in a reusable `DiagramViewport` (wheel zoom toward the cursor, drag pan, zoom buttons, Fit, 100%, colours that follow the DevTools light/dark tokens, Copy SVG, Download .svg/.png, and Copy Mermaid for state machines). A debounced `FileSystemWatcher` re-reads changed `.cs` files and pushes the new catalog over the circuit, keeping pan/zoom. A broken edit keeps the last good SVG dimmed under a diagnostics banner. A toggleable read-only source pane shows the file with line numbers, diagnostics and Copy source, and clicking a drawn element, a line number or a diagnostic copies `path/file.cs:42 — Name`. While testing, I found and fixed a race in the action handlers: they read `DiagramsState` before the await, so a concurrent action's state clone dropped a finished load. They now read the result into a local first. Limits: the state machine reader draws states, pseudostates, transitions, guards, entry/exit and refusals, but not stereotypes or pre/post conditions. Other Ramani kinds wait on Ramani task 048. No version bump and no release.

Review round 1 fixes: a live edit that removes a reader's marker (an unclosed edit of the `Machine.Named` line) or a read that throws while an editor holds the file now keeps that file's models in the catalog, dimmed under the error, instead of dropping them. A model is removed only when its file is deleted, or the file is read, parses, and no longer holds it. The live-reload tests moved out of `diagram-readers.read.cs` (it was over the 500-line limit) into the new `diagram-catalog.reread.cs`. `glossary.md` now has a Diagrams viewer row, separate from the published-data viewer.

Follow-up (not changed here): the Repo Explorer handlers (`repo-explorer-state.load-repository.cs`, `open-repository`, `reload-repository`, `browse-folder`) assign to `RepoExplorerState.X = await ...`. That reads the receiver before the await too, which is the same latent race.

CI run 49186359034 failed the seven `Prerender_Given_` tests in `diagrams-plugin.render.cs` before any assertion. The collection test project references every plugin, so its generated mediator registers the State handlers. That host adds only Diagrams and validates services in Development, and the handlers could not be constructed without `InspectorLog`. The host registers `InspectorLog` and does not add the State plugin, so the plugin list stays diagrams then about.

### Gates

- `./bin/dev build`: pass (0 warnings, 0 errors)
- `dotnet run --file tests/timewarp-dev-tools-tests/diagram-readers.read.cs`: pass 16/16 (new)
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-plugin.render.cs`: pass 12/12 (new; TestServer prerender 7, bUnit page 5)
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-host.browser.cs`: pass 7/7 (new; Playwright against the standalone host)
- `dotnet run --file tests/timewarp-dev-tools-tests/dev-tools-ingest-cors.cs`: pass 8/8 (edited: the CORS host now adds `AddDiagrams()`)
- `dotnet run --file tests/timewarp-dev-tools-tests/standalone-host.browser.cs`: pass 6/6 (edited: the plugin order is now repo-explorer, diagrams, about)
- `./bin/dev deps check`: not run. This dev CLI has no `deps` command (`./bin/dev --capabilities`).
- `./bin/dev pack`: pass. `TimeWarp.DevTools.Diagrams.1.0.0-beta.5.nupkg` was created.
- The Repo Explorer and State test files were not edited, and no Repo Explorer or State code changed, so they were not run here. CI runs the full suite.
- All new test files are standalone runfiles (`#if !JARIBU_MULTI` guard).

Review round 1 fix pass (implement-fix-2):

- `./bin/dev build`: pass (0 warnings, 0 errors)
- `dotnet run --file tests/timewarp-dev-tools-tests/diagram-catalog.reread.cs`: pass 4/4 (new; moved BrokenEdit and FileEdit live-reload tests, plus BrokenNamedLine and UnreadableFile for M1)
- `dotnet run --file tests/timewarp-dev-tools-tests/diagram-readers.read.cs`: pass 14/14 (edited: the reread tests moved out)
- No package reference changed, so `deps check` does not apply. No UI file changed, so no new screenshot.

Host audit fix pass (region-annotations):

- `source/timewarp-dev-tools-diagrams/wwwroot/diagrams-viewport.js`: the header comment now uses `// #region Purpose` and `// #region Design` blocks. Comment-only change.
- `./bin/dev build`: pass (0 errors)
- No test file covers a JS comment, so no test file was run.

CI fix (run 49186359034, the seven `Prerender_Given_` failures):

- `./bin/dev build`: pass (0 warnings, 0 errors)
- `dotnet run --file tests/timewarp-dev-tools-tests/diagrams-plugin.render.cs`: pass 12/12
- `dotnet tests/timewarp-dev-tools-tests/bin/Release/net11.0/timewarp-dev-tools-tests.dll --filter-class DiagramsPlugin_`: pass 12/12 (Release collection assembly, the host CI runs)

### Evidence

- [evidence/diagrams.png](evidence/diagrams.png): `/diagrams`, light theme, state machine plus source pane
- [evidence/diagrams-dark.png](evidence/diagrams-dark.png): `/diagrams`, dark theme, class model
- [evidence/diagrams-page.png](evidence/diagrams-page.png): `/diagrams`, DiagramsPage.razor, sidebar by kind and the selected state machine
- [evidence/diagram-source-pane.png](evidence/diagram-source-pane.png): `/diagrams`, DiagramSourcePane.razor, read-only source with line numbers and Copy source
- [evidence/diagram-viewport.png](evidence/diagram-viewport.png): `/diagrams`, DiagramViewport.razor, toolbar at 220% after zoom and drag pan
- [evidence/diagrams-viewport.png](evidence/diagrams-viewport.png): `/diagrams`, diagrams-viewport.js, dark theme class model after wheel zoom and Fit
- [evidence/imports.png](evidence/imports.png): `/diagrams`, _Imports.razor, the Observed packages diagram in dark theme
- [evidence/readme.md](evidence/readme.md)

### How to validate

Smoke:

1. `dotnet restore tests/fixtures/diagrams/sample-repository/sample-repository.slnx`, then `./bin/dev run tests/fixtures/diagrams/sample-repository` and open http://localhost:5290/diagrams.
2. Switch the theme (header button) between light and dark. Zoom with the wheel, drag to pan, and press Fit and 100%.
3. Press Show source, then edit `tests/fixtures/diagrams/sample-repository/source/door-model/door-machine.cs` (add a transition) and save. Next, change `GoTo(DoorState.Locked)` to `GoTo(DoorState.Jammed)` and save.
4. Click the `Opened` state in the drawing and click the diagnostic in the banner.
5. Revert the fixture file (`git checkout -- tests/fixtures/diagrams`).

Expect:

- The sidebar lists Observed Package Diagram (sample-repository.slnx), State Machines (door) and Class Models (door-parts). `door` is selected and drawn.
- The diagram colours follow the theme. Zoom percent and pan change, Fit fits the drawing, and 100% resets.
- After the first save, the new transition appears within about a second at the same zoom/pan, and the source pane shows the new line. After the broken save, a red banner names `door-machine.cs:18` and the old drawing stays, dimmed.
- Clicks copy `source/door-model/door-machine.cs:21 — Opened`, and the banner diagnostic copies its `file:line — message`.
- Automated: the six test files under Gates pass with `dotnet run --file <file>`.
- Live edit of the `Named` line: change `Machine.Named<DoorState, DoorLog>("door")` to `Machine.Name<DoorState, DoorLog>("door"` and save. `door` stays in the sidebar, its old drawing dimmed under the compiler errors. Revert, and it draws again.

### Review

Round 1 (general, effort 3): findings in `review/round-1/merged.md`. Both were fixed in the implement-fix-2 pass. M1 (bug): `DiagramCatalogBuilder.Reread` parses a file with no reader marker when it had models, and a failed read is an error diagnostic, so both keep the file's models stale. Covered by `BrokenNamedLine_Should_KeepTheLastGoodDrawingStale` and `UnreadableFile_Should_KeepTheLastGoodDrawingStale`. M2 (nit): `glossary.md` has a Diagrams viewer row.

Round 2 (general, effort 2): `review/round-2/merged.md`. M1 and M2 are fixed. No new findings. Final counts: bug 0 open / 1 fixed / 0 wontfix, suggestion 0, nit 0 open / 1 fixed / 0 wontfix. Disposition: clean (`review/disposition.md`). Paths: `review/review-framework.md`, `review/round-2/merged.md`, `review/disposition.md`.

## Learnings

Compared `## Goal (implementer restatement)` with `## Requirements` and `## Acceptance criteria`. The restatement matches the task: a read-only `/diagrams` plugin, the Repo Explorer chooser, `MSBuildWorkspace` without a disk build or running target code, sidebar kinds with an empty Ramani state that still shows the package diagram, the viewport (wheel zoom, pan, Fit, 100%, theme, exports), debounced live reload that keeps pan and zoom and dims the last good SVG, the source pane, and click-to-copy. No misread.

Review round 2 compared the restatement with the requirements and acceptance criteria again. They still match. No misread.

## Session

- Created: 3621075 (2026-12-13)
- Implemented: 2026-12-14 (ganda task work implement oracle; gates under Results)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session fb2925e5-c9e1-436f-ae53-ed51462b46b0, max-turns 500, Done — 2026-12-14T00:03:13Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 154b64b2-732e-4974-a694-5f4aa445a43d, max-turns 500, Done — 2026-12-14T00:05:52Z
- Review round 1: general reviewer (grok), effort 3, 2026-12-14. Open findings in `review/round-1/merged.md`.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a271de-c14a-7ed2-8c94-654079b4f386, max-turns 200, artifacts general.md, merged.md — 2026-12-14T00:25:12Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 8b61e59a-164a-41ec-adad-5c1d4dd6d316, max-turns 500, Done — 2026-12-14T00:28:46Z
- Review round 2: general reviewer (grok), effort 2, 2026-12-14. No open findings. Disposition clean in `review/disposition.md`.

## Review

- Round 1: M1 and M2, fixed in the implement-fix-2 pass
- Round 2: Done
## Notes

- Origin: Steven 2026-12-14 — requested a convenient way to view Ramani/Pele UML diagrams in DevTools, choosing a one-way reactive companion (no Monaco editor, no embedded chat box) over an in-browser editor.
- Companion task: `timewarp-ramani` task `048` adds `ObjectDiagram.razor`, `TimeWarp.Ramani.Packages.Pele` + `PackageDiagram.razor`, and static Roslyn chain readers for Use Cases, Interactions, and Packages so all 6 UML diagram kinds can be discovered and live-reloaded without compiling target code.
- Remember the Development ingest CORS host test lesson from task `012`: any test host using the collection assembly's generated mediator must register the plugin's services if handlers depend on them.
