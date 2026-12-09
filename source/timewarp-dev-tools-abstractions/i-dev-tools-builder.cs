#region Purpose
// The registration API a host uses to compose plugins at build time.
#endregion

#region Design
// Lives in the contract so a plugin package can ship its own extension, for example
// devtools.AddStatePlugin(), without referencing the shell. The shell implements it.
// Plugins are added by type or instance. There is no runtime assembly discovery.
#endregion

namespace TimeWarp.DevTools;

public interface IDevToolsBuilder
{
  IServiceCollection ServiceCollection { get; }

  IDevToolsBuilder AddPlugin(DevToolsPlugin devToolsPlugin);
}

public static class DevToolsBuilderExtensions
{
  public static IDevToolsBuilder AddPlugin<TPlugin>(this IDevToolsBuilder devToolsBuilder)
    where TPlugin : DevToolsPlugin, new()
  {
    ArgumentNullException.ThrowIfNull(devToolsBuilder);
    return devToolsBuilder.AddPlugin(new TPlugin());
  }
}
