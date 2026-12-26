#!/usr/bin/env -S dotnet --
#:sdk Microsoft.NET.Sdk.Web
#:package TimeWarp.Jaribu
#:package Shouldly
#:package Microsoft.AspNetCore.TestHost
#:package TimeWarp.Mediator
#:package TimeWarp.Mediator.Generators
#:package TimeWarp.Amuru
#:project $(SourceDirectory)timewarp-dev-tools-shell/timewarp-dev-tools-shell.csproj
#:project $(SourceDirectory)timewarp-dev-tools-repo-explorer/timewarp-dev-tools-repo-explorer.csproj
#:property PublishAot=false

#region Purpose
// The repo explorer registers as id repo-explorer and maps the fixture repository in a test host.
#endregion

#region Design
// The standalone host registers the plugin with no path (it reads RepoExplorer:RepositoryRoot),
// so this file builds its own host and adds the plugin with the fixture repository at
// tests/fixtures/repo-explorer/sample-repository. One test reads the standalone host's sources to
// check that registration. SetupOnce restores the fixture (no package, so no network) and fetches
// the prerendered page once, keeping the map that host's RepositoryExplorer built: a workspace load
// takes seconds and every assertion reads the same map. Warm the host before checking the map or a
// message. A held load checks the first response separately. The tree opens collapsed at the project level (task 019) and the Routes group's areas start
// closed (task 021), so the page holds the areas with their counts, the projects and the overview
// but no route, slice or type row; the route, slice and type checks read the map the page rendered. An error boundary would show data-qa=plugin-error, so the message tests assert that
// marker is absent. A message page renders the repository chooser in place; a map page offers it
// behind Change repository. The browser flows (typing a path, browsing folders, the popover, the
// bounded layout) are in standalone-host.browser.cs; the tree's behavior is repo-explorer-tree.render.cs.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace RepoExplorerPlugin_
{
  using System.Globalization;
  using System.Text.Json;
  using Microsoft.AspNetCore.Builder;
  using Microsoft.AspNetCore.Hosting;
  using Microsoft.AspNetCore.TestHost;
  using Microsoft.Extensions.DependencyInjection;
  using TimeWarp.Amuru;
  using TimeWarp.DevTools.RepoExplorer;
  using TimeWarp.DevTools.RepoExplorer.Loading;
  using TimeWarp.DevTools.RepoExplorer.Map;
  using TimeWarp.DevTools.Shell;
  using TimeWarp.Mediator.Generated;
  using TimeWarp.State;

  [TestTag("RepoExplorer")]
  [Timeout(300_000)]
  public class Render_Given_
  {
    private static string FixtureHtml = "";
    private static RepositoryMap? FixtureRepositoryMap;

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Render_Given_>();

    public static async Task SetupOnce()
    {
      CommandOutput commandOutput = await DotNet.Restore()
        .WithProject(RepoExplorerHost.FixtureSolution())
        .WithNoValidation()
        .CaptureAsync();
      commandOutput.Success.ShouldBeTrue(commandOutput.Combined);

      (FixtureHtml, FixtureRepositoryMap) = await RepoExplorerHost.GetPageAndMapAsync(RepoExplorerHost.FixtureRoot());
    }

    public static async Task PendingLoad_Should_RenderLoadingLineBeforeCompletion()
    {
      HeldRepositoryLoader heldRepositoryLoader = new();
      (WebApplication webApplication, HttpClient sourceHttpClient) = await RepoExplorerHost.StartAsync(RepoExplorerHost.FixtureRoot(), heldRepositoryLoader);
      await using WebApplication startedWebApplication = webApplication;
      using HttpClient httpClient = sourceHttpClient;
      try
      {
        string html = await httpClient.GetStringAsync(new Uri("/repo-explorer", UriKind.Relative)).WaitAsync(TimeSpan.FromSeconds(10));
        html.ShouldContain("data-qa=\"repo-explorer-loading\"");
        html.ShouldContain("Loading the repository...");
      }
      finally
      {
        heldRepositoryLoader.Release();
        await webApplication.Services.GetRequiredService<RepositoryExplorer>().GetAsync();
      }
    }

    public static async Task PluginEndpoint_Should_ListRepoExplorerThenAbout()
    {
      (WebApplication webApplication, HttpClient sourceHttpClient) = await RepoExplorerHost.StartAsync(RepoExplorerHost.FixtureRoot());
      await using WebApplication startedWebApplication = webApplication;
      using HttpClient httpClient = sourceHttpClient;

      string json = await httpClient.GetStringAsync(new Uri("/_devtools/plugins", UriKind.Relative));
      using JsonDocument jsonDocument = JsonDocument.Parse(json);
      string?[] ids = [.. jsonDocument.RootElement.GetProperty("plugins").EnumerateArray().Select(plugin => plugin.GetProperty("id").GetString())];

      ids.ShouldBe(["repo-explorer", "about"]);
      jsonDocument.RootElement.GetProperty("plugins")[0].GetProperty("assembly").GetString().ShouldBe(typeof(RepoExplorerPlugin).Assembly.GetName().Name);
    }

    public static async Task FixturePage_Should_RenderTheMapNotAMessage()
    {
      FixtureHtml.ShouldContain("data-qa=\"repo-explorer\"");
      FixtureHtml.ShouldContain("data-qa=\"repo-explorer-summary\"");
      FixtureHtml.ShouldContain("sample-repository.slnx");
      FixtureHtml.ShouldContain("aria-current=\"page\" data-plugin-id=\"repo-explorer\"");
      FixtureHtml.ShouldNotContain("data-qa=\"repo-explorer-message\"");
      FixtureHtml.ShouldNotContain("data-qa=\"plugin-error\"");
      await Task.CompletedTask;
    }

    public static async Task FixturePage_Should_OfferTheChooserBehindChangeRepository()
    {
      string change = RepoExplorerHost.Element(FixtureHtml, "data-qa=\"repo-explorer-change\"");
      change.ShouldContain("aria-expanded=\"false\"");
      FixtureHtml.ShouldContain("data-qa=\"repo-explorer-reload\"");
      FixtureHtml.ShouldNotContain("data-qa=\"repo-explorer-chooser\"");
      FixtureHtml.ShouldNotContain("data-qa=\"repo-explorer-browser\"");
      await Task.CompletedTask;
    }

    public static async Task FixturePage_Should_SplitIntoTheTreeAndTheOverview()
    {
      FixtureHtml.ShouldContain("data-qa=\"repo-explorer-sidebar\"");
      FixtureHtml.ShouldContain("data-qa=\"repo-explorer-detail\"");
      FixtureHtml.ShouldContain("data-qa=\"repo-explorer-overview\"");
      RepoExplorerHost.Element(FixtureHtml, "data-qa=\"repo-explorer-project-count\"").ShouldContain("data-shown=\"2\" data-total=\"2\"");
      RepoExplorerHost.Element(FixtureHtml, "data-qa=\"repo-explorer-hidden-tests\"").ShouldContain("data-count=\"0\"");
      FixtureHtml.ShouldNotContain("data-qa=\"repo-explorer-slice\"");
      FixtureHtml.ShouldNotContain("data-qa=\"repo-explorer-type\"");
      FixtureHtml.ShouldNotContain("data-qa=\"repo-explorer-selection\"");
      RepoExplorerHost.Text(FixtureHtml, "data-qa=\"repo-explorer-overview-routes\"").ShouldBe("4");
      await Task.CompletedTask;
    }

    public static async Task FixtureOverview_Should_ListEveryProjectWithItsSliceRootAndTypeCount()
    {
      RepositoryMap repositoryMap = FixtureRepositoryMap.ShouldNotBeNull();
      foreach (ProjectMap projectMap in repositoryMap.Projects)
      {
        string row = RepoExplorerHost.ProjectRow(FixtureHtml, projectMap.Name);
        row.ShouldContain(projectMap.RelativePath);
        row.ShouldContain(projectMap.SliceRoot);
        RepoExplorerHost.Text(row, "class=\"number\"").ShouldBe(projectMap.TypeCount.ToString(CultureInfo.InvariantCulture));
        row.ShouldContain("data-test-reference=\"false\" data-test-path=\"false\"");
        RepoExplorerHost.Element(FixtureHtml, $"data-node-key=\"project:{projectMap.RelativePath}\"").ShouldContain("aria-expanded=\"false\"");
      }

      await Task.CompletedTask;
    }

    public static async Task FixturePage_Should_ListBothProjects()
    {
      FixtureHtml.ShouldContain("data-project=\"sample-application\"");
      FixtureHtml.ShouldContain("data-project=\"sample-contracts\"");
      FixtureHtml.IndexOf("data-project=\"sample-application\"", StringComparison.Ordinal)
        .ShouldBeLessThan(FixtureHtml.IndexOf("data-project=\"sample-contracts\"", StringComparison.Ordinal));
      await Task.CompletedTask;
    }

    public static async Task FixtureMap_Should_ListSlicesByTier()
    {
      RepositoryMap repositoryMap = FixtureRepositoryMap.ShouldNotBeNull();

      RepoExplorerHost.Slices(repositoryMap, "sample-contracts").ShouldBe(["Admin.Roles/Product", "Todos/Product", "Applications/Platform", "Substrate/Substrate", "Outside slices/Outside"]);
      RepoExplorerHost.Slices(repositoryMap, "sample-application").ShouldBe(["Admin.Roles/Product", "Todos/Product", "Outside slices/Outside"]);
      await Task.CompletedTask;
    }

    public static async Task FixtureMap_Should_ListTypes()
    {
      RepositoryMap repositoryMap = FixtureRepositoryMap.ShouldNotBeNull();
      TypeMap[] typeMaps = [.. repositoryMap.Projects.SelectMany(projectMap => projectMap.Slices).SelectMany(sliceMap => sliceMap.Types)];
      string[] fullNames = [.. typeMaps.Select(typeMap => typeMap.FullName)];

      fullNames.ShouldContain("Sample.Features.Todos.GetTodo.Query");
      fullNames.ShouldContain("Sample.Features.Admin.Roles.Pages.GetRole");
      fullNames.ShouldContain("Sample.Features.Applications.ApplicationState");
      fullNames.ShouldContain("Sample.Features.BaseComponent");
      fullNames.ShouldContain("Sample.Foundation.ApiRouteAttribute");
      fullNames.ShouldContain("Sample.Hosting.SampleHost");
      typeMaps.ShouldContain(typeMap => typeMap.Location.StartsWith("source/sample-contracts/todos-contracts.cs:", StringComparison.Ordinal));
      await Task.CompletedTask;
    }

    public static async Task FixturePage_Should_GroupRoutesByAreaInTheTree()
    {
      RepoExplorerHost.Element(FixtureHtml, "data-qa=\"repo-explorer-route-count\"").ShouldContain("data-shown=\"4\" data-total=\"4\"");
      RepoExplorerHost.Element(FixtureHtml, "data-area=\"admin\"").ShouldContain("data-count=\"1\" data-missing=\"0\" data-open=\"false\"");
      RepoExplorerHost.Element(FixtureHtml, "data-area=\"todos\"").ShouldContain("data-count=\"3\" data-missing=\"1\" data-open=\"false\"");
      FixtureHtml.IndexOf("data-area=\"admin\"", StringComparison.Ordinal).ShouldBeLessThan(FixtureHtml.IndexOf("data-area=\"todos\"", StringComparison.Ordinal));
      FixtureHtml.IndexOf("data-qa=\"repo-explorer-routes-root\"", StringComparison.Ordinal)
        .ShouldBeLessThan(FixtureHtml.IndexOf("data-qa=\"repo-explorer-tree-root\"", StringComparison.Ordinal));
      FixtureHtml.ShouldContain("data-qa=\"repo-explorer-area-no-handler\"");
      RepoExplorerHost.Text(FixtureHtml, "data-qa=\"repo-explorer-overview-areas\"").Trim().ShouldBe("2");
      RepoExplorerHost.Text(FixtureHtml, "data-qa=\"repo-explorer-overview-no-handler\"").ShouldBe("1");
      await Task.CompletedTask;
    }

    public static async Task FixturePage_Should_HaveNoRoutesTableAndNoTypeAnchors()
    {
      FixtureHtml.ShouldNotContain("data-qa=\"repo-explorer-routes\"");
      FixtureHtml.ShouldNotContain("data-qa=\"repo-explorer-handler-link\"");
      FixtureHtml.ShouldNotContain("id=\"type-");
      FixtureHtml.ShouldNotContain("#type-");
      await Task.CompletedTask;
    }

    public static async Task FixtureRoutes_Should_HaveALinkAndAHandlerOrNone()
    {
      RepositoryMap repositoryMap = FixtureRepositoryMap.ShouldNotBeNull();

      RoutePath.Ordered(repositoryMap)
        .Select(routeMap => $"{NodeRoute.RouteSubPath(routeMap)}={RoutePath.AreaOf(routeMap.Template)}={routeMap.HandlerTypeMap?.FullName ?? "none"}")
        .ShouldBe
        ([
          "routes/get/api-admin-roles-roleid=admin=Sample.Features.Admin.Roles.Application.GetRoleHandler",
          "routes/post/api-todos=todos=Sample.Features.Todos.Application.CreateTodoApplication.Handler",
          "routes/delete/api-todos-todoid=todos=none",
          "routes/get/api-todos-todoid=todos=Sample.Features.Todos.Application.GetTodoHandler",
        ]);
      foreach (RouteMap routeMap in repositoryMap.Routes)
      {
        NodeRoute.Match(repositoryMap, NodeRoute.RouteSubPath(routeMap)).Key.ShouldBe(RoutePath.RouteKey(routeMap));
      }

      await Task.CompletedTask;
    }

    public static async Task MissingRepositoryPath_Should_RenderAMessage()
    {
      string missing = Path.Combine(Path.GetTempPath(), "repo-explorer-missing-" + Guid.NewGuid().ToString("N"));

      string html = await RepoExplorerHost.GetPageAsync(missing);

      html.ShouldContain("data-qa=\"repo-explorer-message\"");
      html.ShouldContain("does not exist");
      html.ShouldContain("data-qa=\"repo-explorer-chooser\"");
      RepoExplorerHost.Element(html, "data-qa=\"repo-explorer-chooser-panel\"").ShouldContain("chooser-panel in-place");
      RepoExplorerHost.Element(html, "data-qa=\"repo-explorer-path\"").ShouldContain($"value=\"{missing}\"");
      html.ShouldNotContain("data-qa=\"repo-explorer-change\"");
      html.ShouldNotContain("data-qa=\"plugin-error\"");
    }

    public static async Task RepositoryRootWithoutSlnx_Should_RenderAMessage()
    {
      string html = await RepoExplorerHost.GetPageAsync(Path.Combine(RepoExplorerHost.FixtureRoot(), "source"));

      html.ShouldContain("data-qa=\"repo-explorer-message\"");
      html.ShouldContain("No .slnx file at the repository root");
      html.ShouldContain("data-qa=\"repo-explorer-chooser\"");
      html.ShouldNotContain("data-qa=\"plugin-error\"");
    }

    public static async Task StandaloneHost_Should_RegisterTheRepoExplorerFromConfiguration()
    {
      string program = await File.ReadAllTextAsync(RepoExplorerHost.RepoFile("source", "timewarp-dev-tools-host", "program.cs"));
      string project = await File.ReadAllTextAsync(RepoExplorerHost.RepoFile("source", "timewarp-dev-tools-host", "timewarp-dev-tools-host.csproj"));

      program.ShouldContain("devToolsBuilder.AddRepoExplorer()");
      project.ShouldContain("timewarp-dev-tools-repo-explorer.csproj");
      project.ShouldContain("<IsPackable>false</IsPackable>");
    }
  }

  file sealed class HeldRepositoryLoader : IRepositoryLoader
  {
    private readonly TaskCompletionSource ReleaseTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public void Release() => ReleaseTaskCompletionSource.TrySetResult();

    public async Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken)
    {
      await ReleaseTaskCompletionSource.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
      return RepositoryLoad.FromMessage("Load released");
    }
  }

  file static class RepoExplorerHost
  {
    public static async Task<(WebApplication HostWebApplication, HttpClient SessionHttpClient)> StartAsync(string repositoryRoot, IRepositoryLoader? repositoryLoader = null)
    {
      WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
      webApplicationBuilder.WebHost.UseTestServer();
      webApplicationBuilder.AddTimeWarpDevTools(devToolsBuilder => devToolsBuilder.AddRepoExplorer(repositoryRoot));
      if (repositoryLoader is not null)
      {
        webApplicationBuilder.Services.AddSingleton(repositoryLoader);
      }

      webApplicationBuilder.Services.AddGeneratedMediator<ClientPipeline>();

      WebApplication webApplication = webApplicationBuilder.Build();
      webApplication.MapTimeWarpDevTools();
      await webApplication.StartAsync();
      return (webApplication, webApplication.GetTestClient());
    }

    public static async Task<(string Html, RepositoryMap? RenderedRepositoryMap)> GetPageAndMapAsync(string repositoryRoot)
    {
      (WebApplication webApplication, HttpClient sourceHttpClient) = await StartAsync(repositoryRoot);
      await using WebApplication startedWebApplication = webApplication;
      using HttpClient httpClient = sourceHttpClient;
      RepositoryExplorerResult repositoryExplorerResult = await webApplication.Services.GetRequiredService<RepositoryExplorer>().GetAsync();
      string html = await httpClient.GetStringAsync(new Uri("/repo-explorer", UriKind.Relative));
      return (html, repositoryExplorerResult.RepositoryMap);
    }

    public static string[] Slices(RepositoryMap repositoryMap, string projectName) =>
      [.. repositoryMap.Projects.Single(projectMap => projectMap.Name == projectName).Slices.Select(sliceMap => $"{sliceMap.Label}/{sliceMap.SliceTier}")];

    public static string ProjectRow(string html, string projectName)
    {
      int start = html.IndexOf($"data-qa=\"repo-explorer-project-row\" data-project=\"{projectName}\"", StringComparison.Ordinal);
      start.ShouldBeGreaterThanOrEqualTo(0, $"No overview row for project {projectName} in the page.");
      int end = html.IndexOf("</tr>", start, StringComparison.Ordinal);
      return html[start..end];
    }

    public static async Task<string> GetPageAsync(string repositoryRoot)
    {
      (WebApplication webApplication, HttpClient sourceHttpClient) = await StartAsync(repositoryRoot);
      await using WebApplication startedWebApplication = webApplication;
      using HttpClient httpClient = sourceHttpClient;
      await webApplication.Services.GetRequiredService<RepositoryExplorer>().GetAsync();
      return await httpClient.GetStringAsync(new Uri("/repo-explorer", UriKind.Relative));
    }

    public static string FixtureRoot() => RepoFile("tests", "fixtures", "repo-explorer", "sample-repository");

    public static string FixtureSolution() => Path.Combine(FixtureRoot(), "sample-repository.slnx");

    public static string Element(string html, string marker)
    {
      int markerIndex = html.IndexOf(marker, StringComparison.Ordinal);
      markerIndex.ShouldBeGreaterThanOrEqualTo(0, $"No element with {marker} in the page.");
      int start = html.LastIndexOf('<', markerIndex);
      int end = html.IndexOf('>', markerIndex);
      return html[start..(end + 1)];
    }

    public static string Text(string html, string marker)
    {
      int markerIndex = html.IndexOf(marker, StringComparison.Ordinal);
      markerIndex.ShouldBeGreaterThanOrEqualTo(0, $"No element with {marker} in the page.");
      int start = html.IndexOf('>', markerIndex) + 1;
      return html[start..html.IndexOf('<', start)];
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
