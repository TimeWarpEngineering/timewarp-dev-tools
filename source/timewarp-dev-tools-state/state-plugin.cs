#region Purpose
// DevTools plugin that shows the State inspector and accepts its ingest posts.
#endregion

#region Design
// Id "state" is the route /state. The shell still owns chrome and ShellState, so this plugin's
// root is the inspector workspace, not a second product header. ConfigureServices registers the
// log and the manifest store. MapEndpoints owns POST /ingest/spans and POST /ingest/manifest.
// WebApplication places user middleware after routing and before the endpoint middleware, so
// UseCors belongs on that pipeline. A startup filter runs before routing and never sees the
// endpoint RequireCors names. RequireCors follows DevToolsIngestCors.IsEnabled.
#endregion

namespace TimeWarp.DevTools.State;

public sealed class StatePlugin : DevToolsPlugin
{
  public const string PluginId = "state";

  public override string Id => PluginId;

  public override string DisplayName => "State";

  public override string Icon => "History";

  public override Type RootComponentType => typeof(Components.Pages.Inspector);

  public override void ConfigureServices(IServiceCollection serviceCollection)
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    base.ConfigureServices(serviceCollection);
    serviceCollection.AddSingleton<InspectorLog>();
    serviceCollection.AddSingleton<InspectorManifest>();
    serviceCollection.AddCors();
    serviceCollection.TryAddEnumerable(ServiceDescriptor.Singleton<IConfigureOptions<CorsOptions>, DevToolsIngestCorsSetup>());
  }

  public override void MapEndpoints(IEndpointRouteBuilder endpointRouteBuilder)
  {
    ArgumentNullException.ThrowIfNull(endpointRouteBuilder);
    base.MapEndpoints(endpointRouteBuilder);
    bool requireCors = DevToolsIngestCors.IsEnabled(endpointRouteBuilder.ServiceProvider);
    if (requireCors)
    {
      if (endpointRouteBuilder is not IApplicationBuilder applicationBuilder)
      {
        throw new InvalidOperationException
        (
          "State ingest CORS is middleware on the host application. Map the State plugin from WebApplication.MapTimeWarpDevTools."
        );
      }

      DevToolsIngestCors.Use(applicationBuilder);
    }

    SpanIngestEndpoint.Map(endpointRouteBuilder, requireCors);
    ManifestIngestEndpoint.Map(endpointRouteBuilder, requireCors);
  }
}
