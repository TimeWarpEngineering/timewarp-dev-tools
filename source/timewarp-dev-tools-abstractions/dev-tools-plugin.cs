#region Purpose
// The plugin contract: what a DevTools plugin supplies to the shell.
#endregion

#region Design
// An abstract class, not an interface with default members, so a plugin overrides only what it
// needs and the shell calls the optional members without casting to the interface.
// The host creates the plugin at registration time (build time), so ConfigureServices runs while
// the service collection is still open and MapEndpoints runs once the app is built.
// Icon is a FluentUI icon name (Regular variant, size 20) so the contract does not reference
// FluentUI. The shell rejects unknown names at registration. Plugins that omit Icon get DefaultIcon.
// Each plugin owns its data source. The contract offers no collector, OTLP receiver, or shared store.
#endregion

namespace TimeWarp.DevTools;

public abstract class DevToolsPlugin
{
  public const string DefaultIcon = "Apps";

  public abstract string Id { get; }

  public abstract string DisplayName { get; }

  public virtual string Icon => DefaultIcon;

  public abstract Type RootComponentType { get; }

  public virtual void ConfigureServices(IServiceCollection serviceCollection)
  {
  }

  public virtual void MapEndpoints(IEndpointRouteBuilder endpointRouteBuilder)
  {
  }
}
