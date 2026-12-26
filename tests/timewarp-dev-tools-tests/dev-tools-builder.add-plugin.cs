#!/usr/bin/env -S dotnet --
#:sdk Microsoft.NET.Sdk.Web
#:package TimeWarp.Jaribu
#:package Shouldly
#:project $(SourceDirectory)timewarp-dev-tools-shell/timewarp-dev-tools-shell.csproj
#:property PublishAot=false

#region Purpose
// AddTimeWarpDevTools registration: plugin validation, ConfigureServices, order, and the built-in About.
#endregion

#region Design
// Uses an empty host builder; nothing is started. The registry is read from the built provider.
// Probe types are local to this file's namespace so the collection project has no name clash.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace DevToolsBuilder_
{
  using Microsoft.AspNetCore.Components;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.Hosting;
  using TimeWarp.DevTools;
  using TimeWarp.DevTools.Shell;
  using TimeWarp.DevTools.Shell.Plugins.About;

  [TestTag("Shell")]
  public class AddPlugin_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<AddPlugin_Given_>();

    public static async Task ValidPlugin_Should_RegisterServicesAndComeBeforeAbout()
    {
      HostApplicationBuilder hostApplicationBuilder = NewBuilder();
      hostApplicationBuilder.AddTimeWarpDevTools(devToolsBuilder => devToolsBuilder.AddPlugin<ProbePlugin>());

      using ServiceProvider serviceProvider = hostApplicationBuilder.Services.BuildServiceProvider();
      IDevToolsPluginRegistry devToolsPluginRegistry = serviceProvider.GetRequiredService<IDevToolsPluginRegistry>();

      devToolsPluginRegistry.Plugins.Select(devToolsPlugin => devToolsPlugin.Id).ShouldBe(["probe", AboutPlugin.PluginId]);
      devToolsPluginRegistry.DefaultDevToolsPlugin.Id.ShouldBe("probe");
      devToolsPluginRegistry.Find("probe").ShouldBeOfType<ProbePlugin>();
      devToolsPluginRegistry.Find("missing").ShouldBeNull();
      serviceProvider.GetRequiredService<ProbeMarker>().ShouldNotBeNull();
      await Task.CompletedTask;
    }

    public static async Task NoPlugins_Should_OpenAbout()
    {
      HostApplicationBuilder hostApplicationBuilder = NewBuilder();
      hostApplicationBuilder.AddTimeWarpDevTools();

      using ServiceProvider serviceProvider = hostApplicationBuilder.Services.BuildServiceProvider();
      IDevToolsPluginRegistry devToolsPluginRegistry = serviceProvider.GetRequiredService<IDevToolsPluginRegistry>();

      devToolsPluginRegistry.Plugins.Count.ShouldBe(1);
      devToolsPluginRegistry.DefaultDevToolsPlugin.ShouldBeOfType<AboutPlugin>();
      await Task.CompletedTask;
    }

    [Input("Probe")]
    [Input("probe_tool")]
    [Input("-probe")]
    [Input("probe--tool")]
    [Input("")]
    public static async Task NonKebabId_Should_Throw(string id)
    {
      HostApplicationBuilder hostApplicationBuilder = NewBuilder();

      Should.Throw<ArgumentException>(() => hostApplicationBuilder.AddTimeWarpDevTools(devToolsBuilder => devToolsBuilder.AddPlugin(new ConfigurablePlugin(id))));
      await Task.CompletedTask;
    }

    public static async Task UnknownIcon_Should_ThrowWithName()
    {
      HostApplicationBuilder hostApplicationBuilder = NewBuilder();
      ArgumentException argumentException = Should.Throw<ArgumentException>
      (
        () => hostApplicationBuilder.AddTimeWarpDevTools(devToolsBuilder => devToolsBuilder.AddPlugin(new ConfigurablePlugin("probe", icon: "Inbox")))
      );
      argumentException.Message.ShouldContain("probe");
      argumentException.Message.ShouldContain("Inbox");
      argumentException.ParamName.ShouldBe("devToolsPlugin");
      await Task.CompletedTask;
    }

    public static async Task DuplicateId_Should_Throw()
    {
      HostApplicationBuilder hostApplicationBuilder = NewBuilder();

      Should.Throw<InvalidOperationException>
      (
        () => hostApplicationBuilder.AddTimeWarpDevTools(devToolsBuilder => devToolsBuilder.AddPlugin<ProbePlugin>().AddPlugin<ProbePlugin>())
      );
      await Task.CompletedTask;
    }

    public static async Task AboutId_Should_ClashWithBuiltIn()
    {
      HostApplicationBuilder hostApplicationBuilder = NewBuilder();

      Should.Throw<InvalidOperationException>
      (
        () => hostApplicationBuilder.AddTimeWarpDevTools(devToolsBuilder => devToolsBuilder.AddPlugin(new ConfigurablePlugin(AboutPlugin.PluginId)))
      );
      await Task.CompletedTask;
    }

    public static async Task NonComponentRoot_Should_Throw()
    {
      HostApplicationBuilder hostApplicationBuilder = NewBuilder();

      Should.Throw<ArgumentException>
      (
        () => hostApplicationBuilder.AddTimeWarpDevTools(devToolsBuilder => devToolsBuilder.AddPlugin(new ConfigurablePlugin("probe", typeof(string))))
      );
      await Task.CompletedTask;
    }

    public static async Task SecondCall_Should_Throw()
    {
      HostApplicationBuilder hostApplicationBuilder = NewBuilder();
      hostApplicationBuilder.AddTimeWarpDevTools();

      Should.Throw<InvalidOperationException>(() => hostApplicationBuilder.AddTimeWarpDevTools());
      await Task.CompletedTask;
    }

    private static HostApplicationBuilder NewBuilder() => Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
  }

  public sealed class ProbeMarker;

  public sealed class ProbePage : ComponentBase;

  public sealed class ProbePlugin : DevToolsPlugin
  {
    public override string Id => "probe";

    public override string DisplayName => "Probe";

    public override Type RootComponentType => typeof(ProbePage);

    public override void ConfigureServices(IServiceCollection services)
    {
      base.ConfigureServices(services);
      services.AddSingleton<ProbeMarker>();
    }
  }

  public sealed class ConfigurablePlugin(string id, Type? rootComponentType = null, string icon = DevToolsPlugin.DefaultIcon) : DevToolsPlugin
  {
    public override string Id => id;

    public override string Icon => icon;

    public override string DisplayName => "Configurable";

    public override Type RootComponentType => rootComponentType ?? typeof(ProbePage);
  }
}
