# TimeWarp.DevTools.RepoExplorer

Repo explorer plugin for [TimeWarp DevTools](https://github.com/TimeWarpEngineering/timewarp-dev-tools).
Point it at a local repository. It opens the `.slnx` at the repository root with Roslyn's MSBuild
workspace and shows the repository's projects, slices, types and `[ApiRoute]` endpoint routes.
Each route links to the type that implements `IRequestHandler<TRequest, TResponse>` for its request.
Every project, slice and type has its own pane and URL.

```csharp
webApplicationBuilder.AddTimeWarpDevTools(devtools => devtools.AddRepoExplorer("/path/to/repository"));
```

`AddRepoExplorer()` with no path reads `RepoExplorer:RepositoryRoot` from configuration.
That path is the first repository the page shows. A missing path, or a repository root with no
`.slnx`, shows a message on the page.

## The page

The page fits the shell's content area: a repository bar on top (the root, the project, type and
route counts, the load time, **Reload** and **Change repository…**), then a sidebar tree and a
detail pane, each scrolling on its own.

- The tree lists **Projects → slices → types** in map order with counts. It opens collapsed at the
  project level; a row opens or closes with a click, Enter or Space.
- The filter box matches a project name, a slice label or a type name, ignoring case. Counts follow
  the filter, and clearing it brings back the tree as you left it.
- **Hide tests** (on by default) hides test projects and says how many. A test project references
  `Microsoft.NET.Test.Sdk`, `TimeWarp.Jaribu`, xunit, NUnit or MSTest; with none of those, a project
  under `tests/` or named `*-tests` is one. The reference half needs a restored repository.
- The detail pane shows the node the URL names, under breadcrumbs (repository › project › slice ›
  type, each a link) and the node's name, kind and `path:line`:
  - **Project:** relative path, slice root, type count, its slices (tier, type count), its types
    (kind, name, `path:line`) and the workspace diagnostics that name its project file.
  - **Slice:** tier, project, type count and its types.
  - **Type:** full name, kind, project, slice, `path:line`, and the routes that name it as their
    request or their handler.
  - **Overview** (the base URL): the solution, the counts, the load time, the workspace
    diagnostics and a projects table, then the routes table when the repository has routes.

## Deep links

Every tree node has a URL under the plugin, so a pane can be bookmarked, sent, reloaded, and reached
with Back and Forward:

| Node | URL |
|------|-----|
| Overview | `/repo-explorer` |
| Project | `/repo-explorer/projects/{project}` |
| Slice | `/repo-explorer/projects/{project}/slices/{slice}` |
| Type | `/repo-explorer/types/{type}` |

Each segment is a slug of the project name, the slice label or the type's full name: lowercase,
then `.`, `` ` ``, `+`, `<`, `>`, `/` and whitespace become `-`, then each run of `-` becomes one
(`Sample.Features.Todos.GetTodo.Query` is `sample-features-todos-gettodo-query`). A click in the
tree changes the URL without reloading the page; opening a URL waits for the map, selects the node
and opens the tree down to it. The URL never names the repository: a link opens the node in the
repository the host maps now. A URL that names no node shows a message, and the tree keeps working.

## Choose the repository

**Change repository…** opens the path box and a **Browse...** control, so the page can map another
repository without a host restart. With no repository mapped they show on the page without a click.

- Type a path (absolute, relative to the host's working folder, or starting with `~`) and press
  Enter or **Open**.
- **Browse...** lists the folders on the machine that runs the host, read by the server: a
  browser's own folder picker does not give the server a path. Walk into a folder, then press
  **Open this folder**. Folders only; hidden folders are not listed (type their path instead). A
  folder with a `.slnx` at its root is marked `.slnx` and has its own **Open** button.
- A path that does not exist, cannot be read, or has no `.slnx` at its root shows the message, and
  the chooser stays usable.
- The choice is held in memory for the running host: every page and a browser reload show it, and
  **Reload** maps it again. It is not written to a settings file, and a host restart goes back to
  the configured path.

- Slices follow TWA0009: the namespace under `TimeWarpSliceRoot` (default `{RootNamespace}.Features`),
  with trailing `Pages`, `Components` and `Application` segments stripped.
- Routes are types with `[ApiRoute("api/...", HttpVerb.X)]`. Handlers are types that implement
  `IRequestHandler<TRequest, TResponse>`, matched on `TRequest`.

The repository must be restored (`dotnet restore`) for types from packages to resolve.
Localhost only: no network call, no AI, no cache on disk. Development only. No authentication.
The browse control lists the host machine's folders, and the path box opens any folder the host
can read, for anyone who can reach the host. Keep the host on localhost.
