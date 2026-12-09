#region Purpose
// The built-in About plugin: lists the registered plugins and the shell version.
#endregion

#region Design
// Ships with the shell and exercises every part of the contract: id, name, icon, root component,
// ConfigureServices (AboutCatalog), and MapEndpoints (GET /_devtools/plugins). The page and the
// endpoint read the same AboutCatalog, so they show the same list.
#endregion

namespace TimeWarp.DevTools.Shell.Plugins.About;

public sealed class AboutPlugin : DevToolsPlugin
{
  public const string PluginId = "about";

  public const string PluginsEndpoint = "/_devtools/plugins";

  public override string Id => PluginId;

  public override string DisplayName => "About";

  public override string Icon => "Info";

  public override Type RootComponentType => typeof(AboutPage);

  public override void ConfigureServices(IServiceCollection serviceCollection)
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    base.ConfigureServices(serviceCollection);
    serviceCollection.TryAddSingleton<AboutCatalog>();
  }

  public override void MapEndpoints(IEndpointRouteBuilder endpointRouteBuilder)
  {
    ArgumentNullException.ThrowIfNull(endpointRouteBuilder);
    base.MapEndpoints(endpointRouteBuilder);
    endpointRouteBuilder.MapGet(PluginsEndpoint, (AboutCatalog aboutCatalog) => Results.Json(aboutCatalog.Read()))
      .WithName("TimeWarpDevToolsPlugins");
  }
}
