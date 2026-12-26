#!/usr/bin/env -S dotnet --
#:sdk Microsoft.NET.Sdk.Web
#:package TimeWarp.Jaribu
#:package Shouldly
#:package bunit
#:package TimeWarp.Mediator
#:package TimeWarp.Mediator.Generators
#:project $(SourceDirectory)timewarp-dev-tools-shell/timewarp-dev-tools-shell.csproj
#:property PublishAot=false

#region Purpose
// bUnit: a plugin whose component throws shows the error panel inside its page, while the
// navigation and another plugin keep working.
#endregion

#region Design
// The services are the ones AddTimeWarpDevTools registers on a host builder, copied into the
// bUnit service collection, plus the generated mediator, without the server-side Razor component
// services (bUnit has its own renderer, NavigationManager, and JS runtime). JS interop is loose: FluentUI and the
// theme sync call JS that bUnit does not run. DevToolsPage is rendered directly with its route
// parameters, and re-rendered with another id to stand in for a navigation.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace PluginHost_
{
  using Bunit;
  using Microsoft.AspNetCore.Components;
  using Microsoft.AspNetCore.Components.Rendering;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.Hosting;
  using TimeWarp.DevTools;
  using TimeWarp.DevTools.Shell;
  using TimeWarp.DevTools.Shell.Components;
  using TimeWarp.Mediator.Generated;
  using TimeWarp.State;

  [TestTag("Shell")]
  public class ErrorBoundary_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<ErrorBoundary_Given_>();

    public static async Task ThrowingPlugin_Should_ShowErrorPanelInsideItsPage()
    {
      await using BunitContext bunitContext = NewContext();

      IRenderedComponent<DevToolsPage> renderedComponent = bunitContext.Render<DevToolsPage>(componentParameterCollectionBuilder => componentParameterCollectionBuilder.Add(devToolsPage => devToolsPage.PluginId, "boom"));

      AngleSharp.Dom.IElement errorElement = renderedComponent.Find("[data-qa=plugin-error]");
      errorElement.TextContent.ShouldContain("Boom stopped working");
      renderedComponent.Find("[data-qa=plugin-error-message]").TextContent.ShouldBe("InvalidOperationException: boom failed");
      renderedComponent.Find(".plugin-host[data-plugin-id=boom] [data-qa=plugin-error]").ShouldNotBeNull();
      renderedComponent.FindAll("[data-qa=plugin-nav] a").Select(linkElement => linkElement.GetAttribute("href")).ShouldBe(["calm", "boom", "about"]);
    }

    public static async Task NewSubPath_Should_RecoverWithinSamePlugin()
    {
      await using BunitContext bunitContext = NewContext();
      IRenderedComponent<DevToolsPage> renderedComponent = bunitContext.Render<DevToolsPage>(componentParameterCollectionBuilder => componentParameterCollectionBuilder.Add(devToolsPage => devToolsPage.PluginId, "boom"));
      renderedComponent.Find("[data-qa=plugin-error]").ShouldNotBeNull();
      PluginHost pluginHost = renderedComponent.FindComponent<PluginHost>().Instance;

      renderedComponent.Render(componentParameterCollectionBuilder => componentParameterCollectionBuilder.Add(devToolsPage => devToolsPage.PluginId, "boom").Add(devToolsPage => devToolsPage.SubPath, "working"));

      renderedComponent.FindAll("[data-qa=plugin-error]").ShouldBeEmpty();
      renderedComponent.FindComponent<BoomPage>().Instance.DevToolsPluginContext.SubPath.ShouldBe("working");
      renderedComponent.FindComponent<PluginHost>().Instance.ShouldBeSameAs(pluginHost);
    }

    public static async Task OtherPlugin_Should_RenderAfterTheThrowingOne()
    {
      await using BunitContext bunitContext = NewContext();
      IRenderedComponent<DevToolsPage> renderedComponent = bunitContext.Render<DevToolsPage>(componentParameterCollectionBuilder => componentParameterCollectionBuilder.Add(devToolsPage => devToolsPage.PluginId, "boom"));
      renderedComponent.FindAll("[data-qa=plugin-error]").Count.ShouldBe(1);

      renderedComponent.Render(componentParameterCollectionBuilder => componentParameterCollectionBuilder.Add(devToolsPage => devToolsPage.PluginId, "calm"));

      renderedComponent.Find("[data-qa=calm-page]").TextContent.ShouldBe("calm and fine");
      renderedComponent.FindAll("[data-qa=plugin-error]").ShouldBeEmpty();
      renderedComponent.Find("[data-qa=plugin-nav] a[aria-current=page]").GetAttribute("href").ShouldBe("calm");
    }

    public static async Task CalmPlugin_Should_NeverShowErrorPanel()
    {
      await using BunitContext bunitContext = NewContext();

      IRenderedComponent<DevToolsPage> renderedComponent = bunitContext.Render<DevToolsPage>(componentParameterCollectionBuilder => componentParameterCollectionBuilder.Add(devToolsPage => devToolsPage.PluginId, "calm"));

      renderedComponent.Find("[data-qa=calm-page]").ShouldNotBeNull();
      renderedComponent.FindAll("[data-qa=plugin-error]").ShouldBeEmpty();
    }

    private static BunitContext NewContext()
    {
      HostApplicationBuilder hostApplicationBuilder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
      hostApplicationBuilder.AddTimeWarpDevTools(devToolsBuilder => devToolsBuilder.AddPlugin<CalmPlugin>().AddPlugin<BoomPlugin>());
      hostApplicationBuilder.Services.AddGeneratedMediator<ClientPipeline>();

      ServiceCollection serviceCollection = new();
      serviceCollection.AddRazorComponents().AddInteractiveServerComponents();
      HashSet<Type> serverTypes = [.. serviceCollection.Select(serviceDescriptor => serviceDescriptor.ServiceType)];

      BunitContext bunitContext = new();
      bunitContext.JSInterop.Mode = JSRuntimeMode.Loose;
      foreach (ServiceDescriptor serviceDescriptor in hostApplicationBuilder.Services.Where(serviceDescriptor => !serverTypes.Contains(serviceDescriptor.ServiceType)))
      {
        bunitContext.Services.Add(serviceDescriptor);
      }

      bunitContext.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
      return bunitContext;
    }
  }

  public sealed class CalmPage : ComponentBase
  {
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      base.BuildRenderTree(builder);
      builder.OpenElement(0, "p");
      builder.AddAttribute(1, "data-qa", "calm-page");
      builder.AddContent(2, "calm and fine");
      builder.CloseElement();
    }
  }

  public sealed class BoomPage : ComponentBase
  {
    [CascadingParameter] public DevToolsPluginContext DevToolsPluginContext { get; set; } = null!;

    protected override void OnInitialized()
    {
      base.OnInitialized();
      if (DevToolsPluginContext.SubPath != "working")
      {
        throw new InvalidOperationException("boom failed");
      }
    }
  }

  public sealed class CalmPlugin : DevToolsPlugin
  {
    public override string Id => "calm";

    public override string DisplayName => "Calm";

    public override Type RootComponentType => typeof(CalmPage);
  }

  public sealed class BoomPlugin : DevToolsPlugin
  {
    public override string Id => "boom";

    public override string DisplayName => "Boom";

    public override Type RootComponentType => typeof(BoomPage);
  }
}
