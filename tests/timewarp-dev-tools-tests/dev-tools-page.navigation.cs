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
// bUnit: the shell's navigation is built from the registry, marks the active plugin, routes "/"
// to the first plugin, and keeps working for an unknown id. The theme switch cycles through
// TimeWarp.State.
#endregion

#region Design
// Same service setup as plugin-host.error-boundary.cs: AddTimeWarpDevTools on a host builder,
// copied into bUnit without the server-side Razor component services, plus the generated mediator.
// The theme switch click goes through ShellState.CycleTheme; IThemeService's JS call is loose.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace DevToolsPage_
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
  public class Navigation_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<Navigation_Given_>();

    public static async Task Registry_Should_ListPluginsInOrderWithAboutLast()
    {
      await using BunitContext bunitContext = NewContext();

      IRenderedComponent<DevToolsPage> renderedComponent = bunitContext.Render<DevToolsPage>();

      renderedComponent.FindAll("[data-qa=plugin-nav] a").Select(linkElement => linkElement.GetAttribute("href")).ShouldBe(["first", "second", "about"]);
      renderedComponent.FindAll("[data-qa=plugin-nav] a span").Select(spanElement => spanElement.TextContent).ShouldBe(["First", "Second", "About"]);
      renderedComponent.Find("[data-qa=product-name]").TextContent.ShouldBe(DevToolsShellInfo.ProductName);
    }

    public static async Task RootRoute_Should_OpenAndMarkFirstPlugin()
    {
      await using BunitContext bunitContext = NewContext();

      IRenderedComponent<DevToolsPage> renderedComponent = bunitContext.Render<DevToolsPage>();

      renderedComponent.Find("[data-qa=plugin-page]").TextContent.ShouldBe("first /first []");
      renderedComponent.FindAll("[data-qa=plugin-nav] a[aria-current=page]").Select(linkElement => linkElement.GetAttribute("href")).ShouldBe(["first"]);
    }

    public static async Task PluginRoute_Should_MarkOnlyThatPlugin()
    {
      await using BunitContext bunitContext = NewContext();

      IRenderedComponent<DevToolsPage> renderedComponent = bunitContext.Render<DevToolsPage>
      (
        componentParameterCollectionBuilder => componentParameterCollectionBuilder.Add(devToolsPage => devToolsPage.PluginId, "second").Add(devToolsPage => devToolsPage.SubPath, "items/7")
      );

      renderedComponent.Find("[data-qa=plugin-page]").TextContent.ShouldBe("second /second [items/7]");
      renderedComponent.FindAll("[data-qa=plugin-nav] a[aria-current=page]").Select(linkElement => linkElement.GetAttribute("href")).ShouldBe(["second"]);
      renderedComponent.Find("[data-plugin-id=first]").GetAttribute("data-active").ShouldBe("false");
    }

    public static async Task UnknownId_Should_ShowNotFoundAndKeepNavigation()
    {
      await using BunitContext bunitContext = NewContext();

      IRenderedComponent<DevToolsPage> renderedComponent = bunitContext.Render<DevToolsPage>(componentParameterCollectionBuilder => componentParameterCollectionBuilder.Add(devToolsPage => devToolsPage.PluginId, "missing"));

      renderedComponent.Find("[data-qa=plugin-not-found]").TextContent.ShouldContain("missing");
      renderedComponent.FindAll("[data-qa=plugin-nav] a").Count.ShouldBe(3);
      renderedComponent.FindAll("[data-qa=plugin-nav] a[aria-current=page]").ShouldBeEmpty();
    }

    public static async Task ThemeSwitch_Should_CycleSystemDarkLight()
    {
      await using BunitContext bunitContext = NewContext();
      IRenderedComponent<DevToolsPage> renderedComponent = bunitContext.Render<DevToolsPage>();
      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=theme-switch]").TextContent.Trim().ShouldBe("Theme: System"));

      renderedComponent.Find("[data-qa=theme-switch]").Click();
      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=theme-switch]").TextContent.Trim().ShouldBe("Theme: Dark"));

      renderedComponent.Find("[data-qa=theme-switch]").Click();
      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=theme-switch]").TextContent.Trim().ShouldBe("Theme: Light"));
    }

    private static BunitContext NewContext()
    {
      HostApplicationBuilder hostApplicationBuilder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
      hostApplicationBuilder.AddTimeWarpDevTools(devToolsBuilder => devToolsBuilder.AddPlugin(new NamedPlugin("first", "First")).AddPlugin(new NamedPlugin("second", "Second")));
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

  public sealed class NamedPage : ComponentBase
  {
    [CascadingParameter] public DevToolsPluginContext? CascadedDevToolsPluginContext { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      base.BuildRenderTree(builder);
      builder.OpenElement(0, "p");
      builder.AddAttribute(1, "data-qa", "plugin-page");
      builder.AddContent(2, $"{CascadedDevToolsPluginContext?.DevToolsPlugin.Id} {CascadedDevToolsPluginContext?.BasePath} [{CascadedDevToolsPluginContext?.SubPath}]");
      builder.CloseElement();
    }
  }

  public sealed class NamedPlugin(string id, string displayName) : DevToolsPlugin
  {
    public override string Id => id;

    public override string DisplayName => displayName;

    public override Type RootComponentType => typeof(NamedPage);
  }
}
