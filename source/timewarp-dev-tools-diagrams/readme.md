# TimeWarp.DevTools.Diagrams

A [TimeWarp DevTools](https://timewarp.software/projects/timewarp-dev-tools/) plugin that draws a local
repository's diagrams and redraws them while the code changes on disk. It is a one-way viewer for an
agentic workflow: an agent or an IDE edits a model's `.cs` file, and the open page shows the new
drawing, the file's source, and any diagnostics. There is no code editor, no chat box, and no layout
editing in the page.

For local development only. Keep the host on localhost. The plugin itself makes no network calls.

Open only repositories you trust. Loading a solution runs an MSBuild
design-time build, which can execute targets from project files and imported `.props` and `.targets`
files. The viewer does not start the application.

This package is the generic viewer: the catalog, the sidebar, the pan/zoom viewport, the source
pane, and live reload. It references no domain package and draws nothing by itself. Each domain
ships a provider package that registers the readers for its models: Ramani's state machines and
class models from `timewarp-ramani`, Muundo's observed package diagram from `timewarp-muundo`.

## Add it to a host

```csharp
webApplicationBuilder.AddTimeWarpDevTools(devtools => devtools.AddDiagrams());
webApplicationBuilder.Services.AddGeneratedMediator<ClientPipeline>();
// Then each provider package's registration, which calls AddDiagramModelReader<T>() or
// AddSolutionDiagramReader<T>() below.
```

timewarp-ganda's DevTools host composes Diagrams with the Ramani and Muundo providers. The
standalone host in timewarp-dev-tools does not add Diagrams, because it bundles only plugins with
no domain dependency.

`AddDiagrams()` reads `Diagrams:RepositoryRoot`, then `RepoExplorer:RepositoryRoot`, so `dev run <path>`
opens the same repository in the Repo Explorer and here. `AddDiagrams(path)` names it in code. The page
can open another repository (typed path or the server-side folder browser); the choice lasts for the
running host. The plugin reuses the Repo Explorer's `.slnx` loader and folder browser, and registers the
services the Repo Explorer's state handlers take, so a host that adds only Diagrams still validates.

## What it shows

The page lists the diagrams of the repository's root `.slnx`, grouped by kind. The kinds come from
the registered readers; with none registered the page lists nothing and says so.

## Write a provider

A provider lives in the domain repository that owns the model, references this package, and
registers its readers:

| Seam | Reads | Called |
|------|-------|--------|
| `IDiagramModelReader` | one C# file (`SourceFile`: path, text, syntax tree, optional project compilation) that holds the reader's `Marker` | on load, and again when that file or its project compilation changes |
| `ISolutionDiagramReader` | the root `.slnx` and its project paths (`SolutionFile`) | on load, and again when a project, solution, props or targets file changes |

```csharp
services.AddDiagramModelReader<MyStateMachineReader>();
services.AddSolutionDiagramReader<MyPackageDiagramReader>();
```

- Set the `DiagramKind` on each `ModelReading`, for example
  `new DiagramKind("state-machine", "State Machines", 10)`. One reader can return several kinds.
  The slug is part of each entry's id, so keep it stable. Lower `Order` groups list first.
- Use `sourceFile.Compilation?.GetSemanticModel(sourceFile.SyntaxTree)` to resolve methods and
  types in other files. The catalog uses the first owning project for a linked file. Live edits
  update project trees and references before redrawing models in affected projects. Standalone files and files
  outside the loaded compilations have syntax only. Reload to pick up project membership changes.
- A reader never restores, builds, or runs the application. Return error diagnostics and no `Svg` to
  keep the last good drawing dimmed. The catalog also reports unexpected reader exceptions on the
  input file and continues with other readers.
- List other files the drawing uses, such as data files, in `ModelReading.DependencyPaths`. Use
  absolute paths or paths relative to the repository root. Changes under the watched root trigger a
  new read of the input. Files in the compilation need no entry.
- `ModelReading.Elements` maps an SVG element's `data-id` to the reference a click copies
  (`DiagramReferences.Format(relativePath, line, name)`).

## The viewport

- Mouse wheel zooms toward the cursor; drag pans; the toolbar has zoom out, zoom in, Fit and 100%.
- Colours follow the DevTools light and dark theme: the viewport maps the `--pele-*` CSS variables
  that a TimeWarp.Pele drawing reads to the DevTools tokens.
- Copy SVG, Download `.svg`, Download `.png` (drawn on a canvas in the browser), and Copy Mermaid when
  the reader supplies one.
- Clicking a drawn element (a state, a class, a project) copies a reference such as
  `source/app/door-machine.cs:42 — Closed` for pasting into an agent session. Clicking a diagnostic, a
  line number, or the model reference copies the same shape.

## Links

Every diagram has a URL under `/diagrams`: its kind's slug, then a slug of its relative path (without
the extension) and its name, as in `/diagrams/state-machine/source-app-door-machine-door`. Picking a
diagram in the sidebar puts it in the address bar, so Back, Forward, a bookmark or a pasted link
selects it. A drawn element adds `/elements/{name}`: clicking an element puts it in the URL, and a
link to it highlights the element and brings it into view. The repository is never in the URL; a link
to a diagram the repository does not have shows a "not found in this repository" note.

When the host also adds the Repo Explorer and it maps the same repository, the selected element gets
an Open in Repo Explorer link to its type's pane, and the source pane's file name links to the first
type the file declares. An element links only when exactly one mapped type has its name, preferring a
type declared in the model file's folder, then one in its project; no match, or more than one, shows
no link. A host without the Repo Explorer shows no links.

The other direction works too. Diagrams registers an `IRelatedLinkContributor`, so the Repo Explorer's
type pane shows a Diagrams group with a link to each diagram whose element resolves to that type by the
rule above (the link opens the diagram with the element highlighted), and its slice pane lists each
diagram whose model file sits in one of the slice's folders. The Repo Explorer does not reference this
package. A live reload of a model updates those links in place.

## Live reload

When the root contains a `.slnx`, Diagrams starts watching before the first read and queues edits
during loading. Live reload reads new and changed `.cs` files under the solution's project folders.
Each batch of edits also redraws the models in the changed projects and their dependents.
Renaming a folder removes the old entries and scans the new location. Editing the solution or
adding, removing or moving a project reloads the whole catalog to refresh the project paths.
Other project, props and targets edits redraw the solution diagrams.

The open page updates over its Blazor circuit and keeps its pan and zoom. An edit that does not
read or validate keeps the last good drawing visible, dimmed, under a banner of diagnostics.
If the watcher cannot start or stops working, the page replaces Live with a warning. Use Reload
to pick up edits and restart watching. After a buffer overflow, Diagrams reloads automatically.
