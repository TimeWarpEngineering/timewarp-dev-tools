#!/usr/bin/env -S dotnet --
#:sdk Microsoft.NET.Sdk.Web
#:package TimeWarp.Jaribu
#:package Shouldly
#:package Microsoft.AspNetCore.TestHost
#:package TimeWarp.Mediator
#:package TimeWarp.Mediator.Generators
#:project $(SourceDirectory)timewarp-dev-tools-shell/timewarp-dev-tools-shell.csproj
#:property PublishAot=false

#region Purpose
// A test-only plugin registered in an in-memory host: it appears in navigation, renders at its
// route, resolves a service it registered, and answers on an endpoint it mapped.
#endregion

#region Design
// One TestServer host per class (SetupOnce / CleanUpOnce). Pages are checked in the server
// prerender HTML, which is the same render tree the circuit starts from. The probe component
// reads its service and the cascading DevToolsPluginContext, so its text proves both.
// The host calls the generated AddGeneratedMediator<ClientPipeline>() like any real host.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace DevToolsShell_
{
  using System.Net;
  using System.Text.Json;
  using Microsoft.AspNetCore.Builder;
  using Microsoft.AspNetCore.Components;
  using Microsoft.AspNetCore.Components.Rendering;
  using Microsoft.AspNetCore.Hosting;
  using Microsoft.AspNetCore.Http;
  using Microsoft.AspNetCore.Routing;
  using Microsoft.AspNetCore.TestHost;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.Hosting;
  using TimeWarp.DevTools;
  using TimeWarp.DevTools.Shell;
  using TimeWarp.Mediator.Generated;
  using TimeWarp.State;

  [TestTag("Shell")]
  public class TestHost_Given_
  {
    private static WebApplication? HostWebApplication;
    private static HttpClient? HostHttpClient;

    [ModuleInitializer]
    internal static void Register() => RegisterTests<TestHost_Given_>();

    public static async Task SetupOnce()
    {
      WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
      webApplicationBuilder.WebHost.UseStaticWebAssets();
      webApplicationBuilder.WebHost.UseTestServer();
      webApplicationBuilder.AddTimeWarpDevTools(devToolsBuilder => devToolsBuilder.AddPlugin<ProbePlugin>());
      webApplicationBuilder.Services.AddGeneratedMediator<ClientPipeline>();

      HostWebApplication = webApplicationBuilder.Build();
      HostWebApplication.MapStaticAssets();
      HostWebApplication.MapTimeWarpDevTools();
      await HostWebApplication.StartAsync();
      HostHttpClient = HostWebApplication.GetTestClient();
    }

    public static async Task CleanUpOnce()
    {
      HostHttpClient?.Dispose();
      HostHttpClient = null;
      if (HostWebApplication is not null)
      {
        await HostWebApplication.DisposeAsync();
        HostWebApplication = null;
      }
    }

    public static async Task PluginsEndpoint_Should_ListProbeThenAbout()
    {
      string json = await HostHttpClient!.GetStringAsync(new Uri("/_devtools/plugins", UriKind.Relative));

      using JsonDocument jsonDocument = JsonDocument.Parse(json);
      jsonDocument.RootElement.GetProperty("shellVersion").GetString().ShouldNotBeNullOrWhiteSpace();
      string?[] ids = [.. jsonDocument.RootElement.GetProperty("plugins").EnumerateArray().Select(plugin => plugin.GetProperty("id").GetString())];
      ids.ShouldBe(["probe", "about"]);
      JsonElement probe = jsonDocument.RootElement.GetProperty("plugins")[0];
      probe.GetProperty("name").GetString().ShouldBe("Probe");
      probe.GetProperty("assembly").GetString().ShouldBe(typeof(ProbePlugin).Assembly.GetName().Name);
      probe.GetProperty("version").GetString().ShouldNotBeNullOrWhiteSpace();
    }

    public static async Task PluginEndpoint_Should_AnswerWithItsService()
    {
      string body = await HostHttpClient!.GetStringAsync(new Uri(ProbePlugin.PingRoute, UriKind.Relative));

      body.ShouldBe(ProbeService.Message);
    }

    public static async Task PluginRoute_Should_RenderInNavigationAndPage()
    {
      string html = await GetPageAsync("/probe");

      html.ShouldContain("data-qa=\"plugin-nav\"");
      html.ShouldContain("href=\"probe\"");
      html.ShouldContain("href=\"about\"");
      html.ShouldContain("aria-current=\"page\" data-plugin-id=\"probe\"");
      html.ShouldContain($"<p data-qa=\"probe-page\">{ProbeService.Message} at /probe []</p>");
    }

    public static async Task RootRoute_Should_OpenFirstPlugin()
    {
      string html = await GetPageAsync("/");

      html.ShouldContain($"<p data-qa=\"probe-page\">{ProbeService.Message} at /probe []</p>");
    }

    public static async Task DeepLink_Should_StayUnderPluginPrefix()
    {
      string html = await GetPageAsync("/probe/runs/42");

      html.ShouldContain($"<p data-qa=\"probe-page\">{ProbeService.Message} at /probe [runs/42]</p>");
      html.ShouldContain("aria-current=\"page\" data-plugin-id=\"probe\"");
    }

    [Input("a.b")]
    [Input("/runs/.hidden")]
    [Input("runs/a.b.?view=one/two")]
    [Input("runs/a%2eb#details")]
    public static async Task FileLink_Should_BeRejectedByContextAndShell(string path)
    {
      DevToolsPluginContext devToolsPluginContext = new(new ProbePlugin(), "");
      Should.Throw<ArgumentException>(() => devToolsPluginContext.Link(path)).ParamName.ShouldBe("relativePath");

      using HttpResponseMessage httpResponseMessage = await HostHttpClient!.GetAsync(new Uri("/probe/" + path.TrimStart('/'), UriKind.Relative));
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    public static async Task Link_Should_AllowDotsOutsideTheExtension()
    {
      DevToolsPluginContext devToolsPluginContext = new(new ProbePlugin(), "");
      string link = devToolsPluginContext.Link("/v1.2/runs.?file=a.b#item.c");
      link.ShouldBe("/probe/v1.2/runs.?file=a.b#item.c");
      (await GetPageAsync(link)).ShouldContain("at /probe [v1.2/runs.]");
    }

    public static async Task MissingAsset_Should_ReturnNotFound()
    {
      using HttpResponseMessage httpResponseMessage = await HostHttpClient!.GetAsync(new Uri("/_content/TimeWarp.DevTools.Shell/missing.css", UriKind.Relative));
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    public static async Task AboutRoute_Should_ListBothPlugins()
    {
      string html = await GetPageAsync("/about");

      html.ShouldContain("data-plugin-id=\"probe\"");
      html.ShouldContain("data-qa=\"about-plugins\"");
      html.ShouldNotContain("data-qa=\"probe-page\"");
    }

    public static async Task UnknownPlugin_Should_ShowNotFoundWithNavigation()
    {
      string html = await GetPageAsync("/nope");

      html.ShouldContain("data-qa=\"plugin-not-found\"");
      html.ShouldContain("data-qa=\"plugin-nav\"");
    }

    private static async Task<string> GetPageAsync(string path)
    {
      using HttpResponseMessage httpResponseMessage = await HostHttpClient!.GetAsync(new Uri(path, UriKind.Relative));
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      return await httpResponseMessage.Content.ReadAsStringAsync();
    }
  }

  public sealed class ProbeService
  {
    public const string Message = "probe-service-ok";

    public string Read() => Message;
  }

  public sealed class ProbePage : ComponentBase
  {
    [Inject] private ProbeService ProbeService { get; set; } = null!;

    [CascadingParameter] public DevToolsPluginContext? CascadedDevToolsPluginContext { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      base.BuildRenderTree(builder);
      builder.OpenElement(0, "p");
      builder.AddAttribute(1, "data-qa", "probe-page");
      builder.AddContent(2, $"{ProbeService.Read()} at {CascadedDevToolsPluginContext?.BasePath} [{CascadedDevToolsPluginContext?.SubPath}]");
      builder.CloseElement();
    }
  }

  public sealed class ProbePlugin : DevToolsPlugin
  {
    public const string PingRoute = "/probe-api/ping";

    public override string Id => "probe";

    public override string DisplayName => "Probe";

    public override string Icon => "Beaker";

    public override Type RootComponentType => typeof(ProbePage);

    public override void ConfigureServices(IServiceCollection services)
    {
      base.ConfigureServices(services);
      services.AddSingleton<ProbeService>();
    }

    public override void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
      base.MapEndpoints(endpoints);
      endpoints.MapGet(PingRoute, (ProbeService probeService) => Results.Text(probeService.Read()));
    }
  }
}
