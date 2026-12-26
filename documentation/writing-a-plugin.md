# Writing a DevTools plugin

A plugin is one tool inside the TimeWarp DevTools shell: the State inspector, a run graph, a
view of the software factory. The shell gives it a page, a navigation entry, and an error panel.
The plugin brings everything else, including its own data.

## 1. Choose the repository, then reference the contract

Dependencies between repositories point one way, down through three layers (task 017):

1. **Foundations:** Pele, State, Mediator.
2. **Platform:** this repository. The plugin contract, the shell, hosting, and the plugins that
   need no domain.
3. **Domains:** Ramani, Muundo, Taratibu, ganda, and any app.

The platform references foundations and never a domain. A domain references the platform's
contract and owns its emitters, its adapters, and its DevTools viewer or provider. A plugin lives
here only when it references no domain package.

- A foundation's viewer lives here, because the platform is built on that foundation. The State
  inspector viewer, package `TimeWarp.DevTools.State` (task 007), lives here.
  `timewarp-state` keeps the emitters (`TimeWarp.State.DevTools.Export` and
  `TimeWarp.State.DevTools.Wasm`) and does not reference this repository.
- A plugin that reads only the repository on disk lives here. The Repo Explorer (task 003) maps
  any C# solution.
- A domain's viewer lives in the domain. The Taratibu run graph (`TimeWarp.Taratibu.DevTools`)
  lives in `timewarp-taratibu`. The ganda board and intake plugins live in `timewarp-ganda`.
- A generic viewer that draws domain data lives here behind a provider contract, and each domain
  ships its provider. Diagrams (`TimeWarp.DevTools.Diagrams`) keeps the viewport, the catalog, and
  live reload here. The Ramani provider lives in `timewarp-ramani` (task 049 there), on
  `TimeWarp.Ramani.Roslyn`. The Muundo package diagram provider lives in `timewarp-muundo`
  (task 014 there).
- An adapter between two domains lives in the domain that drives it. `TimeWarp.Ramani.Taratibu`
  journals Ramani machines into a Taratibu journal, so it lives in `timewarp-ramani`.

The check is `ganda task wave`. It orders whole repositories, so a ring between repositories means
a reference points the wrong way. Fix the reference. Do not split the wave.

Do not use "every input is a published package" as the test. That test only says a plugin can
build here. It does not say which way the dependency points, and it let Diagrams take Ramani and
Muundo references that closed a ring through `timewarp-taratibu`.

Reference `TimeWarp.DevTools.Abstractions`. That package depends on ASP.NET Core and does not
reference `TimeWarp.State`. A Razor class library (`Microsoft.NET.Sdk.Razor`) is the usual
project type. The host references `TimeWarp.DevTools.Shell`. The plugin does not.

## 2. Derive from `DevToolsPlugin`

```csharp
public sealed class RunGraphPlugin : DevToolsPlugin
{
  public override string Id => "run-graph";             // kebab-case, the route is /run-graph
  public override string DisplayName => "Run graph";     // navigation label
  public override string Icon => "Flowchart";            // FluentUI icon name, Regular, size 20
  public override Type RootComponentType => typeof(RunGraphPage);

  public override void ConfigureServices(IServiceCollection serviceCollection)
  {
    base.ConfigureServices(serviceCollection);
    serviceCollection.AddSingleton<RunGraphSource>();
  }

  public override void MapEndpoints(IEndpointRouteBuilder endpointRouteBuilder)
  {
    base.MapEndpoints(endpointRouteBuilder);
    endpointRouteBuilder.MapPost("/run-graph/ingest", (RunGraphSource runGraphSource, RunGraphEvent runGraphEvent) => runGraphSource.Add(runGraphEvent));
  }
}
```

- `Id` must match `^[a-z0-9]+(-[a-z0-9]+)*$`. Two plugins cannot share an id, and `about` is taken.
- `Icon` is optional. It defaults to `Apps`. An unknown name throws `ArgumentException` when
  the host adds the plugin.
- `ConfigureServices` and `MapEndpoints` are optional. `ConfigureServices` runs once, when the host
  adds the plugin. `MapEndpoints` runs once, when the host maps the shell.
- Each plugin owns its data source. The shell has no shared collector, OTLP receiver, or event
  store. Map your own ingest route, read SigNoz, or read a CLI's JSON output.

### State ingest wire

The State viewer and the State emitters share one JSON wire. `TimeWarp.State.DevTools.Export`
owns the document types. The viewer references that package and does not declare a second copy.

- `POST /ingest/spans` and `POST /ingest/manifest` each carry an integer `SchemaVersion`.
  The JSON name matches the rest of those documents (`Spans`, `Manifests`). The viewer accepts
  the current version and the previous one. It ignores fields it does not know. A missing
  `SchemaVersion`, and the value 0, mean version 1, the shape shipped before the field existed.
  timewarp-state task 176 adds the field. The constant lives in the Export package, and both
  routes use that one number.
- Span tag names are the public constants on `InspectorCapture` in the Export package
  (`ActionTagName`, `StateTypeTagName`, and the rest of that list). Callers use the constants.
- `StateManifest.Version` is the manifest document's own number. It is not `SchemaVersion`.

## 3. Write the root component

The root component is any Razor component. It needs no `@page`. The shell renders it at
`/{id}` and at every path below it, and cascades a `DevToolsPluginContext`:

```razor
@code {
  [CascadingParameter] public DevToolsPluginContext? CascadedDevToolsPluginContext { get; set; }
}

<p>Showing @CascadedDevToolsPluginContext?.SubPath</p>
<a href="@CascadedDevToolsPluginContext?.Link("runs/42")">Run 42</a>
```

- `CascadedDevToolsPluginContext.BasePath` is `/{id}`. `CascadedDevToolsPluginContext.SubPath` is the rest of the URL, without a leading
  slash (`runs/42` for `/run-graph/runs/42`). Build deep links with `CascadedDevToolsPluginContext.Link(...)` so they
  stay under the plugin's prefix.
- A sub path whose last segment has a file extension (`/run-graph/a.json`) is not routed to the
  plugin. The shell reserves these paths for static files, so `Link` throws `ArgumentException`.
  Dots in earlier segments are allowed (`/run-graph/v1.2/runs`).
- The page renders with interactive server rendering. Styles go in the component's `.razor.css`;
  the host's scoped CSS bundle includes them.
- The shell fills the window and its content area scrolls, so the header and the navigation stay in
  place. A page taller than the window needs no `overflow` rule of its own. FluentUI's default
  styles clip `body` (`overflow: hidden`), so a page-level scroll never shows.
- If the component throws, the shell shows an error panel in the plugin's page with a Retry
  button. Navigation and the other plugins keep working.
- The shell's own state (theme) is not part of the contract.
  The shell registers TimeWarp.State states from each plugin's assembly. Skip that registration
  in `ConfigureServices`. For the host's generated mediator to register the handlers, opt in with
  `[assembly: MediatorAssembly]` and `[assembly: MediatorScope(typeof(ClientPipeline))]`.

### Links into another plugin's panes

A plugin can add links to the Repo Explorer's type and slice panes without referencing the Repo
Explorer, and the Repo Explorer never references it. Implement `IRelatedLinkContributor` from the
contract and register it in `ConfigureServices`:

```csharp
serviceCollection.TryAddEnumerable(ServiceDescriptor.Singleton<IRelatedLinkContributor, RunGraphLinks>());
```

- `GetLinksAsync` gets a `RelatedLinkRequest` for the node on screen.
  `RelatedLinkRequest.TypeRequest` provides `TypeFullName` and an optional `DeclaringFile`.
  `RelatedLinkRequest.FoldersRequest` provides the slice's `Folders`. Paths are relative to
  `RepositoryRoot`. Return
  `RelatedLink(label, kind, href)` items, or none. The pane shows them under the contributor's
  `Group` heading, and shows no heading when no contributor returns a link.
- A contributor that throws, or does not answer within the Repo Explorer's
  `RelatedLinksTimeoutMilliseconds`, gets a one-line failure note under its heading. The rest of
  the pane renders.
- Return your contributor's full repository path from `RepositoryRoot` so Repo Explorer can name
  it when the repositories differ. Leave it null if your contributor works across repositories.
  Reading this property must never start a load.
- Raise `LinksChanged` when your answers may have changed (a live reload). The pane asks again for
  the node on screen.

Diagrams contributes its "Diagrams" group this way (task 029).

## 4. Compose a host

A host is a small web project. It picks its plugins at build time:

```csharp
WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(args);
webApplicationBuilder.AddTimeWarpDevTools(devtools => devtools
  .AddPlugin<RunGraphPlugin>()
  .AddPlugin<StatePlugin>());
webApplicationBuilder.Services.AddGeneratedMediator<ClientPipeline>();

WebApplication webApplication = webApplicationBuilder.Build();
webApplication.MapStaticAssets();
webApplication.MapTimeWarpDevTools();
webApplication.Run();
```

- The host references `TimeWarp.DevTools.Shell`, the plugin packages, `TimeWarp.Mediator`, and
  `TimeWarp.Mediator.Generators` (`PrivateAssets="all"`). The generator runs in the host and
  registers the shell's state handlers (and any plugin's). `MapTimeWarpDevTools` stops with a
  message when that registration is missing.
- Plugins appear in navigation in the order they are added. The built-in About plugin is last.
  `/` opens the first plugin.
- There is no runtime discovery. A plugin is in the host because the host's code adds it.
- The host project belongs to the app. `TimeWarp.DevTools.Hosting` adds that project
  (`AddTimeWarpDevTools<TProject>()`) in run mode only. This repository publishes no default
  host package. The timewarp-architecture template host calls `AddState()` to register
  `TimeWarp.DevTools.State`.

A plugin package can offer its own registration helper:

```csharp
public static IDevToolsBuilder AddRunGraph(this IDevToolsBuilder devtools) =>
  devtools.AddPlugin<RunGraphPlugin>();
```

## 5. Run it

- Standalone: `dotnet run --project <your host>`. This repository's own standalone host is
  `source/timewarp-dev-tools-host`.
- From an Aspire AppHost: reference `TimeWarp.DevTools.Hosting` and call
  `distributedApplicationBuilder.AddTimeWarpDevTools<Projects.my_devtools_host>()`. The host is added in run mode only,
  with a dashboard link labelled "TimeWarp DevTools". Publish output has no DevTools resource.

DevTools is a development tool. It has no authentication. Do not expose it beyond localhost.

## 6. Test it

`tests/timewarp-dev-tools-tests/dev-tools-shell.test-host.cs` registers a test-only plugin in an
in-memory host and checks navigation, the route, a service, and an endpoint. Copy that shape.
