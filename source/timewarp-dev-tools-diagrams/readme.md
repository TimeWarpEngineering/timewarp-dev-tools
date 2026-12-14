# TimeWarp.DevTools.Diagrams

A [TimeWarp DevTools](https://timewarp.software/projects/timewarp-dev-tools/) plugin that draws a local
repository's diagrams and redraws them while the code changes on disk. It is a one-way viewer for an
agentic workflow: an agent or an IDE edits a model's `.cs` file, and the open page shows the new
drawing, the file's source, and any diagnostics. There is no code editor, no chat box, and no layout
editing in the page.

Dev-only. Localhost only. It makes no network call, builds nothing to disk, and never runs the
repository's code.

## Add it to a host

```csharp
webApplicationBuilder.AddTimeWarpDevTools(devtools => devtools.AddDiagrams());
webApplicationBuilder.Services.AddGeneratedMediator<ClientPipeline>();
```

`AddDiagrams()` reads `Diagrams:RepositoryRoot`, then `RepoExplorer:RepositoryRoot`, so `dev run <path>`
opens the same repository in the Repo Explorer and here. `AddDiagrams(path)` names it in code. The page
can open another repository (typed path or the server-side folder browser); the choice lasts for the
running host. The plugin reuses the Repo Explorer's `.slnx` loader and folder browser, and registers the
services the Repo Explorer's state handlers take, so a host that adds only Diagrams still validates.

## What it shows

The page lists the diagrams of the repository's root `.slnx`, grouped by kind:

| Kind | Read from | Drawn by |
|------|-----------|----------|
| Observed Package Diagram | the `.slnx` and project files (`TimeWarp.Muundo`) | `TimeWarp.Muundo.Pele` |
| State Machines | `Machine.Named<S, C>(name)...Build()` chains | Pele state statements, the same shape `TimeWarp.Ramani.Pele` writes |
| Class Models | `ClassModel.Named(name)...Build()` chains | Ramani's own `ClassModelBuilder` replayed from the syntax, then `TimeWarp.Ramani.Classes.Pele` |

Models are read from C# syntax only (Roslyn `MSBuildWorkspace` finds the files; each file is parsed from
disk). An argument that is not a constant (a string literal, `nameof`, or an enum member) cannot be read
without running the code, and is reported as a diagnostic. Stereotypes (`.Apply(new X(...))`,
`.ApplyProfile<T>()`) and operation conditions need the repository's types and are not drawn.

A reader for another Ramani kind (use cases, interactions, object models, declared packages; Ramani task
048) implements `IDiagramModelReader` and is registered with `TryAddEnumerable`. The sidebar groups and
the viewport pick it up with no other change.

## The viewport

- Mouse wheel zooms toward the cursor; drag pans; the toolbar has zoom out, zoom in, Fit and 100%.
- Colours follow the DevTools light and dark theme (`--pele-*` mapped to the DevTools tokens).
- Copy SVG, Download `.svg`, Download `.png` (drawn on a canvas in the browser), and Copy Mermaid for
  state machines.
- Clicking a state, a class or a project copies a reference such as
  `source/app/door-machine.cs:42 — Closed` for pasting into an agent session. Clicking a diagnostic, a
  line number, or the model reference copies the same shape.

## Live reload

A debounced `FileSystemWatcher` watches the repository. A changed `.cs` file is re-read and its models
are redrawn; a project or solution change redraws the observed package diagram. The open page updates
over its Blazor circuit and keeps its pan and zoom. An edit that does not read or does not validate
keeps the last good drawing visible, dimmed, under a banner of the diagnostics. Reload reloads the whole
solution (for a new project or a watcher that could not start).
