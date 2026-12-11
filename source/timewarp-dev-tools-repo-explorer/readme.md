# TimeWarp.DevTools.RepoExplorer

Repo explorer plugin for [TimeWarp DevTools](https://github.com/TimeWarpEngineering/timewarp-dev-tools).
Point it at a local repository. It opens the `.slnx` at the repository root with Roslyn's MSBuild
workspace and shows the repository's projects, slices, types and `[ApiRoute]` endpoint routes.
Each route links to the type that implements `IRequestHandler<TRequest, TResponse>` for its request.

```csharp
webApplicationBuilder.AddTimeWarpDevTools(devtools => devtools.AddRepoExplorer("/path/to/repository"));
```

`AddRepoExplorer()` with no path reads `RepoExplorer:RepositoryRoot` from configuration.
That path is the first repository the page shows. A missing path, or a repository root with no
`.slnx`, shows a message on the page.

## Choose the repository

The page has a path box and a **Browse...** control, so it can map another repository without a
host restart.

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
