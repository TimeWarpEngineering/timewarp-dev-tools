# TimeWarp.DevTools.RepoExplorer

Repo explorer plugin for [TimeWarp DevTools](https://github.com/TimeWarpEngineering/timewarp-dev-tools).
Point it at a local repository. It opens the `.slnx` at the repository root with Roslyn's MSBuild
workspace and shows the repository's projects, slices, types and `[ApiRoute]` endpoint routes.
Each route reads as a chain: route → request → the type that implements
`IRequestHandler<TRequest, TResponse>` for that request. Every route, project, slice and type has
its own pane and URL.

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

- The tree lists **Routes** by area, then **Projects → slices → types** in map order, with counts.
  It opens collapsed: areas and projects closed. A row opens or closes with a click, Enter or Space.
  Use Up and Down to move between rows, Home and End to reach the first and last rows.
  Right expands a row or moves to its first child. Left collapses it or moves to its parent.
- An area is the first template segment after `api/` (`api/admin/roles` is in `admin`); a template
  with one segment is its own area (`health`). An area row lists its routes (verb and template) and
  says how many have no handler; a route with no handler is marked `no handler`. A repository with
  no routes has no Routes group.
- The filter box matches a route (verb and template, request or handler name), an area, a project
  name, a slice label or a type name, ignoring case. Counts follow the filter, and clearing it brings
  back the tree as you left it. Press `/` outside a text field to focus the filter. Escape clears
  the filter and returns focus to the tree.
- **Jump to…** (`Ctrl+K`, `Cmd+K` on a Mac, anywhere on the page) opens a search over every type,
  route, slice and project, test projects included. Exact names rank first, then prefixes, then
  substrings, then capital initials (`CRH` finds `CreateRoleHandler`); ties go by the project's
  order in the map, then by name. The chips (Types, Routes, Slices, Projects) show each kind's
  matches and turn a kind on or off; the list shows the first 50 and says how many matched. Up and
  Down move the highlight, whose kind, project › slice and `path:line` show beside the list.
  Enter opens it in the tree and the URL (Back returns), and Escape closes the box and puts focus
  back where it was.
- **Hide tests** (on by default) hides test projects and says how many. A test project references
  `Microsoft.NET.Test.Sdk`, `TimeWarp.Jaribu`, xunit, NUnit or MSTest; with none of those, a project
  under `tests/` or named `*-tests` is one. The reference half needs a restored repository.
- The map includes source-generated code: the documents the project's source generators add to its
  compilation. A generated-only type (declared only in generated code) carries a `generated` mark.
  **Hide generated** (on by default) hides generated-only types and says how many; a link to one
  turns it off. Generators run only when the project's analyzer references resolve, so a
  repository that is not restored may show less generated code; an analyzer reference that does
  not resolve is listed in the workspace diagnostics.
- Slices follow TWA0009: the namespace under `TimeWarpSliceRoot` (default `{RootNamespace}.Features`),
  with trailing `Pages`, `Components` and `Application` segments stripped.
- A project whose slice root matches no namespace in it carries an **unmatched root** mark in the tree
  and the overview, with a hint naming the root it looked for and saying to set
  `TimeWarpSliceRoot`. The overview says how many projects have an unmatched slice root out of the total.
  Their types still list under **Outside slices**.
- Routes are types with `[ApiRoute("api/...", HttpVerb.X)]`. Handlers are types that implement
  `IRequestHandler<TRequest, TResponse>`, matched on `TRequest`.
- The detail pane shows the node the URL names, under breadcrumbs (repository › project › slice ›
  type, each a link, or repository › Routes › area › route) and the node's name, kind and
  `path:line`:
  - **Route:** the chain card (VERB template → request → handler, each type a link to its pane with
    its project, slice and `path:line`; a missing handler is a marked card), the verb, template,
    area, request, handler and the handler's `path:line`, the other verbs on the same template, and
    the rest of the area.
  - **Project:** relative path, slice root, type count, its slices (tier, type count), its types
    (kind, name, `path:line`) and the workspace diagnostics that name its project file.
  - **Slice:** tier, project, type count and its types.
  - **Type:** full name, kind, project, slice, `path:line`, every declaration of the type
    (handwritten files first, then generated ones by hint name, each marked `generated` with the
    comment line its generator wrote under the auto-generated marker), and the routes that name it
    as their request or their handler, each a link to its route pane. **View source** on a
    generated declaration shows its text read-only, from the compilation: the whole file, or the
    400 lines around the declaration in a long one.
  - **Overview** (the base URL): the solution, the counts (types, generated-only types, routes,
    route areas and routes without a handler), the load time, the workspace diagnostics and a projects table.
  - **Label:** one slice label across the projects: how many projects have it, its type total, and
    each project's slice (tier, type count), each a link to its pane.
- **Features × projects** (the view switch in the bar, beside **Detail**) shows the matrix of slice
  labels against projects in the detail area: each cell is the type count of that project's slice
  of the label, empty when the project has none. Labels sort by total types, with **Outside
  slices** (types outside every slice root) last; projects keep the map's order, and a project with
  no types is left out. A cell links to the slice, a project header to the project, a label to its
  label pane. Its own filter box narrows the labels; **Hide tests** drops test projects' columns.
  The tree keeps its selection under the matrix, **Detail** links back to it, and Back returns.

## Deep links

Every tree node has a URL under the plugin, so a pane can be bookmarked, sent, reloaded, and reached
with Back and Forward:

| Node | URL |
|------|-----|
| Overview | `/repo-explorer` |
| Project | `/repo-explorer/projects/{project}` |
| Slice | `/repo-explorer/projects/{project}/slices/{slice}` |
| Type | `/repo-explorer/types/{type}` |
| Route | `/repo-explorer/routes/{verb}/{template}` |
| Features × projects | `/repo-explorer/matrix` |
| Label | `/repo-explorer/labels/{label}` |

Each segment is a slug of the project name, the slice label or the type's full name: lowercase,
then `.`, `` ` ``, `+`, `<`, `>`, `/` and whitespace become `-`, then each run of `-` becomes one
(`Sample.Features.Todos.GetTodo.Query` is `sample-features-todos-gettodo-query`). A route's verb is
lowercased, and its template keeps only letters, digits, `-` and `_`: everything else becomes `-`,
runs collapse and the ends are trimmed (`GET api/todos/{TodoId}` is `routes/get/api-todos-todoid`;
`routes/get/api/todos/{TodoId}` opens it too). When several projects declare a handwritten type with
the same full name, the first in map order keeps `{type}` and later ones get `{type}-2`, `{type}-3`,
and so on. A generated-only type whose full name another
type already links to (for example a handwritten type of the same name in another project) gets
`{type}-generated` instead, so both open their own pane. A click in the
tree changes the URL without reloading the page; opening a URL waits for the map, selects the node
and opens the tree down to it. The URL never names the repository: a link opens the node in the
repository the host maps now. A URL that names no node shows a message, and the tree keeps working.

## Related links

Another plugin can add links to the type and slice panes by registering an `IRelatedLinkContributor`
(from `TimeWarp.DevTools.Abstractions`); this plugin references none of them. The pane asks each one
about the node on screen only (a type by full name and declaring file, a slice by its folders) and
shows its links under the contributor's group name, for example Diagrams. No contributor, or no link,
shows no group. A contributor that throws, or does not answer within
`RepoExplorer:RelatedLinksTimeoutMilliseconds` (5000 by default), gets a one-line note and the rest of
the pane renders. A contributor's `LinksChanged` makes the pane ask again, so links follow a live reload.

## Choose the repository

**Change repository…** opens the path box and a **Browse...** control, so the page can map another
repository without a host restart. With no repository mapped they show on the page without a click.

- Type a path (absolute, relative to the host's working folder, or starting with `~`) and press
  Enter or **Open**.
- **Browse...** lists the folders on the machine that runs the host, read by the server: a
  browser's own folder picker does not give the server a path. Walk into a folder, then press
  **Open this folder**. Folders only; hidden folders are not listed (type their path instead). A
  folder with a `.slnx` at its root is marked `.slnx` and has its own **Open** button.
- **Recent** lists up to eight distinct repositories mapped during this host session, most recent
  first. Select a path to reopen it. The list clears when the host restarts.
- A path that does not exist, cannot be read, or has no `.slnx` at its root shows the message, and
  the chooser stays usable.
- The choice is held in memory for the running host: every page and a browser reload show it, and
  **Reload** maps it again. It is not written to a settings file, and a host restart goes back to
  the configured path.

The repository must be restored (`dotnet restore`) for types from packages to resolve.
Localhost only: no network call, no AI, no cache on disk. Development only. No authentication.
The browse control lists the host machine's folders, and the path box opens any folder the host
can read, for anyone who can reach the host. Keep the host on localhost.
