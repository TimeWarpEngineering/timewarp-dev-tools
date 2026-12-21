#!/usr/bin/env -S dotnet --
#:sdk Microsoft.NET.Sdk.Web
#:package TimeWarp.Jaribu
#:package Shouldly
#:package Microsoft.AspNetCore.TestHost
#:package TimeWarp.Mediator
#:package TimeWarp.Mediator.Generators
#:project $(SourceDirectory)timewarp-dev-tools-shell/timewarp-dev-tools-shell.csproj
#:project $(SourceDirectory)timewarp-dev-tools-state/timewarp-dev-tools-state.csproj
#:property PublishAot=false

#region Purpose
// The State plugin registers as id state and its inspector page renders in a test host.
#endregion

#region Design
// The standalone host does not register State: State needs an app that posts to it. This file
// builds its own host and adds State.
// Prerender HTML is the same tree the circuit starts from. An error boundary would replace the
// workspace with data-qa=plugin-error, so the test asserts that marker is absent.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace StatePlugin_
{
  using System.Text.Json;
  using Microsoft.AspNetCore.Builder;
  using Microsoft.AspNetCore.Hosting;
  using Microsoft.AspNetCore.TestHost;
  using Microsoft.Extensions.DependencyInjection;
  using TimeWarp.DevTools.Shell;
  using TimeWarp.DevTools.State;
  using TimeWarp.Mediator.Generated;
  using TimeWarp.State;

  [TestTag("State")]
  public class Render_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<Render_Given_>();

    public static async Task PluginEndpoint_Should_ListStateThenAbout()
    {
      (WebApplication webApplication, HttpClient sourceHttpClient) = await StatePluginHost.StartAsync();
      await using WebApplication startedWebApplication = webApplication;
      using HttpClient httpClient = sourceHttpClient;

      string json = await httpClient.GetStringAsync(new Uri("/_devtools/plugins", UriKind.Relative));
      using JsonDocument jsonDocument = JsonDocument.Parse(json);
      string?[] ids = [.. jsonDocument.RootElement.GetProperty("plugins").EnumerateArray().Select(plugin => plugin.GetProperty("id").GetString())];

      ids.ShouldBe(["state", "about"]);
      jsonDocument.RootElement.GetProperty("plugins")[0].GetProperty("name").GetString().ShouldBe("State");
      jsonDocument.RootElement.GetProperty("plugins")[0].GetProperty("assembly").GetString().ShouldBe(typeof(StatePlugin).Assembly.GetName().Name);
    }

    public static async Task StateRoute_Should_RenderTheInspector()
    {
      (WebApplication webApplication, HttpClient sourceHttpClient) = await StatePluginHost.StartAsync();
      await using WebApplication startedWebApplication = webApplication;
      using HttpClient httpClient = sourceHttpClient;

      string html = await httpClient.GetStringAsync(new Uri("/state", UriKind.Relative));

      html.ShouldContain("data-qa=\"state-inspector\"");
      html.ShouldContain("data-qa=\"filter\"");
      html.ShouldContain("data-qa=\"empty\"");
      html.ShouldContain("aria-current=\"page\" data-plugin-id=\"state\"");
      html.ShouldNotContain("data-qa=\"plugin-error\"");
    }

    public static async Task RootRoute_Should_OpenTheStatePlugin()
    {
      (WebApplication webApplication, HttpClient sourceHttpClient) = await StatePluginHost.StartAsync();
      await using WebApplication startedWebApplication = webApplication;
      using HttpClient httpClient = sourceHttpClient;

      string html = await httpClient.GetStringAsync(new Uri("/", UriKind.Relative));

      html.ShouldContain("data-qa=\"state-inspector\"");
      html.ShouldNotContain("data-qa=\"plugin-error\"");
    }

    public static async Task StandaloneHost_Should_NotRegisterState()
    {
      string program = await File.ReadAllTextAsync(StatePluginHost.RepoFile("source", "timewarp-dev-tools-host", "program.cs"));
      string project = await File.ReadAllTextAsync(StatePluginHost.RepoFile("source", "timewarp-dev-tools-host", "timewarp-dev-tools-host.csproj"));

      program.ShouldNotContain("StatePlugin");
      program.ShouldNotContain("AddState");
      project.ShouldNotContain("timewarp-dev-tools-state");
    }
  }

  file static class StatePluginHost
  {
  public static async Task<(WebApplication HostWebApplication, HttpClient SessionHttpClient)> StartAsync()
  {
    WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
    webApplicationBuilder.WebHost.UseTestServer();
    webApplicationBuilder.AddTimeWarpDevTools(devToolsBuilder => devToolsBuilder.AddState());
    webApplicationBuilder.Services.AddGeneratedMediator<ClientPipeline>();

    WebApplication webApplication = webApplicationBuilder.Build();
    webApplication.MapTimeWarpDevTools();
    await webApplication.StartAsync();
    return (webApplication, webApplication.GetTestClient());
  }

  public static string RepoFile(params string[] parts)
  {
    DirectoryInfo? directoryInfo = new FileInfo(ThisFile()).Directory;
    while (directoryInfo is not null && !File.Exists(Path.Combine(directoryInfo.FullName, "timewarp-dev-tools.slnx")))
    {
      directoryInfo = directoryInfo.Parent;
    }

    string root = directoryInfo?.FullName ?? throw new InvalidOperationException("No timewarp-dev-tools.slnx above the test file.");
    return Path.Combine([root, .. parts]);
  }

  private static string ThisFile([CallerFilePath] string callerPath = "") => callerPath;
  }
}
