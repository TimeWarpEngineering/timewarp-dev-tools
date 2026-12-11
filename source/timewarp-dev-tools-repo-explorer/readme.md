# TimeWarp.DevTools.RepoExplorer

Repo explorer plugin for [TimeWarp DevTools](https://github.com/TimeWarpEngineering/timewarp-dev-tools).
Point it at a local repository. It opens the `.slnx` at the repository root with Roslyn's MSBuild
workspace and shows the repository's projects, slices, types and `[ApiRoute]` endpoint routes.
Each route links to the type that implements `IRequestHandler<TRequest, TResponse>` for its request.

```csharp
webApplicationBuilder.AddTimeWarpDevTools(devtools => devtools.AddRepoExplorer("/path/to/repository"));
```

`AddRepoExplorer()` with no path reads `RepoExplorer:RepositoryRoot` from configuration.
A missing path, or a repository root with no `.slnx`, shows a message on the page.

- Slices follow TWA0009: the namespace under `TimeWarpSliceRoot` (default `{RootNamespace}.Features`),
  with trailing `Pages`, `Components` and `Application` segments stripped.
- Routes are types with `[ApiRoute("api/...", HttpVerb.X)]`. Handlers are types that implement
  `IRequestHandler<TRequest, TResponse>`, matched on `TRequest`.

The repository must be restored (`dotnet restore`) for types from packages to resolve.
Localhost only: no network call, no AI, no cache on disk. Development only. No authentication.
