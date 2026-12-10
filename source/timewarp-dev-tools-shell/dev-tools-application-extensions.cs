#region Purpose
// Host-side entry points: AddTimeWarpDevTools registers the shell and its plugins,
// MapTimeWarpDevTools maps the shell's pages and every plugin's endpoints.
#endregion

#region Design
// External plugins come first in registration order, then the built-in About plugin, so "/" opens
// the host's first plugin and a host with no plugins still shows About.
// The shell registers Razor components with interactive server rendering, FluentUI, and
// TimeWarp.State (AddTimeWarpState, AddTimeWarpStateBlazor). AddTimeWarpState scans only the
// assemblies it is given; an empty list means the calling assembly, which would miss a plugin's
// states. The shell assembly and every plugin assembly are passed, so ShellState and a plugin
// state such as InspectorState both register. The host must also call the
// generated AddGeneratedMediator<ClientPipeline>() (TimeWarp.Mediator.Generators), because a
// library cannot run the mediator generator for its host. MapTimeWarpDevTools checks for it and
// names the fix.
// MapTimeWarpDevTools adds antiforgery (MapRazorComponents requires it) and does not map static
// files: the host calls MapStaticAssets, which needs the host's static web assets manifest.
// AddTimeWarpDevTools may run once per host; a second call is an error.
#endregion

namespace TimeWarp.DevTools.Shell;

public static class DevToolsApplicationExtensions
{
  public static TBuilder AddTimeWarpDevTools<TBuilder>(this TBuilder builder, Action<IDevToolsBuilder>? configure = null)
    where TBuilder : IHostApplicationBuilder
  {
    ArgumentNullException.ThrowIfNull(builder);
    IServiceCollection serviceCollection = builder.Services;
    if (serviceCollection.Any(serviceDescriptor => serviceDescriptor.ServiceType == typeof(IDevToolsPluginRegistry)))
    {
      throw new InvalidOperationException("AddTimeWarpDevTools was already called on this host.");
    }

    DevToolsBuilder devToolsBuilder = new(serviceCollection);
    configure?.Invoke(devToolsBuilder);
    devToolsBuilder.AddPlugin(new AboutPlugin());

    DevToolsPluginRegistry devToolsPluginRegistry = devToolsBuilder.Build();
    serviceCollection.AddSingleton<IDevToolsPluginRegistry>(devToolsPluginRegistry);
    serviceCollection.AddRazorComponents().AddInteractiveServerComponents();
    serviceCollection.AddFluentUIComponents();
    Assembly shellAssembly = typeof(DevToolsApplicationExtensions).Assembly;
    Assembly[] stateAssemblies =
    [
      shellAssembly,
      .. devToolsPluginRegistry.Plugins
        .Select(devToolsPlugin => devToolsPlugin.GetType().Assembly)
        .Where(pluginAssembly => pluginAssembly != shellAssembly)
    ];
    serviceCollection.AddTimeWarpState(timeWarpStateOptions => timeWarpStateOptions.Assemblies = stateAssemblies);
    serviceCollection.AddTimeWarpStateBlazor();
    return builder;
  }

  public static WebApplication MapTimeWarpDevTools(this WebApplication webApplication)
  {
    ArgumentNullException.ThrowIfNull(webApplication);
    IDevToolsPluginRegistry devToolsPluginRegistry = webApplication.Services.GetService<IDevToolsPluginRegistry>()
      ?? throw new InvalidOperationException("Call builder.AddTimeWarpDevTools() before app.MapTimeWarpDevTools().");
    IServiceProviderIsService serviceProviderIsService = webApplication.Services.GetRequiredService<IServiceProviderIsService>();
    if (!serviceProviderIsService.IsService(typeof(ISender<ClientPipeline>)))
    {
      throw new InvalidOperationException
      (
        "TimeWarp DevTools needs the host's generated mediator. Reference TimeWarp.Mediator.Generators " +
        "from the host and call builder.Services.AddGeneratedMediator<ClientPipeline>() " +
        "(namespace TimeWarp.Mediator.Generated)."
      );
    }

    webApplication.UseAntiforgery();
    foreach (DevToolsPlugin devToolsPlugin in devToolsPluginRegistry.Plugins)
    {
      devToolsPlugin.MapEndpoints(webApplication);
    }

    webApplication.MapRazorComponents<App>()
      .AddInteractiveServerRenderMode();
    return webApplication;
  }
}
