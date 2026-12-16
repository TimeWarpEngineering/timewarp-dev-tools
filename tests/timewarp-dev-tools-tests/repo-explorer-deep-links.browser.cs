#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:package TimeWarp.Amuru
#:package TimeWarp.Amuru.Tools
#:package Microsoft.Playwright
#:property PublishAot=false

#region Purpose
// Closed-box check of the Repo Explorer's deep links in a real browser (task 020): a cold load of a
// type, project or slice URL shows its pane with the tree opened to the node, a reload restores it,
// a tree click changes the URL with no page reload, Back and Forward move between panes, and a URL
// that names an unknown node shows a message while the tree keeps working.
// Task 021: a cold route link shows the route pane (chain card, other verbs, rest of the area) with
// its area open in the tree, survives a reload, moves to another route and back, and an area row
// opens and closes without moving the pane or the URL.
#endregion

#region Design
// The host setup is repo-explorer-layout.browser.cs's: restore the Repo Explorer fixture, build the
// standalone host (Release), start it on a free loopback port with RepoExplorer__RepositoryRoot set to
// the fixture, install Chromium. Every test opens a new browser context at its URL, so each load is
// cold for the browser while the host keeps one map (D2: the URL names no repository, and a link
// starts no load of another one). "No page reload" is a value the test stores on window before the
// clicks and reads after them: a document load would drop it. Back and Forward are the browser's own
// history (GoBack, GoForward), which the shell's router turns into a new sub-path for the page.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace RepoExplorerDeepLinks_
{
  using System.Net;
  using System.Net.Sockets;
  using Microsoft.Playwright;
  using TimeWarp.Amuru;

  [TestTag("ClosedBox")]
  [Timeout(900_000)]
  public class Browser_Given_
  {
    private const string HandlerType = "types/sample-features-todos-application-gettodohandler";
    private const string ApplicationProject = "projects/sample-application";
    private const string TodosSlice = "projects/sample-application/slices/todos";
    private const string GetTodoRoute = "routes/get/api-todos-todoid";
    private const string DeleteTodoRoute = "routes/delete/api-todos-todoid";
    private static CancellationTokenSource? HostCancellationTokenSource;
    private static Task<CommandOutput>? HostRun;
    private static Uri? BaseUri;
    private static IPlaywright? Playwright;
    private static IBrowser? Browser;

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Browser_Given_>();

    public static async Task SetupOnce()
    {
      CommandOutput restoreCommandOutput = await DotNet.Restore()
        .WithProject(Path.Combine(FixturesRoot(), "sample-repository", "sample-repository.slnx"))
        .WithNoValidation()
        .CaptureAsync();
      restoreCommandOutput.Success.ShouldBeTrue(restoreCommandOutput.Combined);

      string hostDirectory = Path.Combine(RepoRoot(), "source", "timewarp-dev-tools-host");
      string hostProject = Path.Combine(hostDirectory, "timewarp-dev-tools-host.csproj");
      CommandOutput commandOutput = await DotNet.Build()
        .WithProject(hostProject)
        .WithConfiguration("Release")
        .WithNoValidation()
        .CaptureAsync();
      commandOutput.Success.ShouldBeTrue(commandOutput.Combined);

      int port = FreePort();
      BaseUri = new Uri($"http://127.0.0.1:{port}/");
      HostCancellationTokenSource = new CancellationTokenSource();
      HostRun = DotNet.Run()
        .WithProject(hostProject)
        .WithConfiguration("Release")
        .WithNoBuild()
        .WithNoLaunchProfile()
        .WithArguments("--urls", BaseUri.ToString().TrimEnd('/'))
        .WithWorkingDirectory(hostDirectory)
        .WithEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development")
        .WithEnvironmentVariable("RepoExplorer__RepositoryRoot", Path.Combine(FixturesRoot(), "sample-repository"))
        .WithNoValidation()
        .CaptureAsync(HostCancellationTokenSource.Token);

      await WaitForHostAsync();

      int install = Microsoft.Playwright.Program.Main(["install", "chromium"]);
      install.ShouldBe(0, "playwright install chromium failed");
      Playwright = await Microsoft.Playwright.Playwright.CreateAsync();
      Browser = await Playwright.Chromium.LaunchAsync
      (
        new BrowserTypeLaunchOptions { Headless = true, IgnoreDefaultArgs = ["--hide-scrollbars"] }
      );
    }

    public static async Task CleanUpOnce()
    {
      if (Browser is not null)
      {
        await Browser.DisposeAsync();
        Browser = null;
      }

      Playwright?.Dispose();
      Playwright = null;
      if (HostCancellationTokenSource is not null)
      {
        await HostCancellationTokenSource.CancelAsync();
        try
        {
          if (HostRun is not null)
          {
            await HostRun;
          }
        }
        catch (OperationCanceledException)
        {
        }

        HostCancellationTokenSource.Dispose();
        HostCancellationTokenSource = null;
      }
    }

    public static async Task ColdTypeLink_Should_ShowItsPaneOpenTheTreeAndSurviveAReload()
    {
      IPage page = await OpenAsync(HandlerType, ColorScheme.Dark);
      try
      {
        await WaitForPaneAsync(page, "type");
        (await page.Locator("[data-qa=repo-explorer-pane-title]").TextContentAsync()).ShouldBe("Sample.Features.Todos.Application.GetTodoHandler");
        (await page.Locator("[data-qa=repo-explorer-type-location]").TextContentAsync() ?? "").ShouldStartWith("source/sample-application/todos-handlers.cs:");
        (await page.Locator("[data-qa=repo-explorer-type-route]").GetAttributeAsync("data-route")).ShouldBe("GET api/todos/{TodoId}");
        (await page.Locator("[data-qa=repo-explorer-type-route]").GetAttributeAsync("data-role")).ShouldBe("handler");
        (await page.Locator("[data-qa=repo-explorer-crumb]").AllTextContentsAsync()).ShouldBe(["sample-repository", "sample-application", "Todos", "GetTodoHandler"]);
        await AssertTreeAsync(page, "type:type-sample-features-todos-application-gettodohandler", projectOpen: true, sliceOpen: true);

        await page.ReloadAsync();
        await page.Locator("[data-qa=repo-explorer][data-interactive=true]").WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
        await WaitForPaneAsync(page, "type");
        new Uri(page.Url).AbsolutePath.ShouldBe("/repo-explorer/" + HandlerType);
        await AssertTreeAsync(page, "type:type-sample-features-todos-application-gettodohandler", projectOpen: true, sliceOpen: true);
      }
      finally
      {
        await page.Context.CloseAsync();
      }
    }

    public static async Task ColdProjectAndSliceLinks_Should_ShowTheirPanes()
    {
      IPage page = await OpenAsync(ApplicationProject, ColorScheme.Light);
      try
      {
        await WaitForPaneAsync(page, "project");
        (await page.Locator("[data-qa=repo-explorer-project-path]").TextContentAsync()).ShouldBe("source/sample-application/sample-application.csproj");
        (await page.Locator("[data-qa=repo-explorer-project-slice]").CountAsync()).ShouldBeGreaterThan(0);
        (await page.Locator("[data-qa=repo-explorer-node][data-node-key=\"project:source/sample-application/sample-application.csproj\"]").GetAttributeAsync("aria-current")).ShouldBe("true");
      }
      finally
      {
        await page.Context.CloseAsync();
      }

      page = await OpenAsync(TodosSlice, ColorScheme.Light);
      try
      {
        await WaitForPaneAsync(page, "slice");
        (await page.Locator("[data-qa=repo-explorer-pane-title]").TextContentAsync()).ShouldBe("Todos");
        (await page.Locator("[data-qa=repo-explorer-slice-tier]").TextContentAsync()).ShouldBe("product");
        (await page.Locator("[data-qa=repo-explorer-crumb]").AllTextContentsAsync()).ShouldBe(["sample-repository", "sample-application", "Todos"]);
        await AssertTreeAsync(page, "project:source/sample-application/sample-application.csproj|slice:Product:Todos", projectOpen: true, sliceOpen: false);
      }
      finally
      {
        await page.Context.CloseAsync();
      }
    }

    public static async Task TreeClicks_Should_ChangeTheUrlWithoutAReloadAndBackForwardShouldMovePanes()
    {
      IPage page = await OpenAsync("", ColorScheme.Dark);
      try
      {
        await WaitForPaneAsync(page, "overview");
        await page.EvaluateAsync("() => { window.repoExplorerMarker = 'kept'; }");

        await page.Locator("[data-qa=repo-explorer-node][data-node-key=\"project:source/sample-application/sample-application.csproj\"]").ClickAsync();
        await WaitForPathAsync(page, ApplicationProject);
        await WaitForPaneAsync(page, "project");
        await page.Locator("[data-qa=repo-explorer-node][data-node-key=\"project:source/sample-application/sample-application.csproj|slice:Product:Todos\"]").ClickAsync();
        await WaitForPathAsync(page, TodosSlice);
        await WaitForPaneAsync(page, "slice");
        await page.Locator("[data-qa=repo-explorer-node][data-node-key=\"type:type-sample-features-todos-application-gettodohandler\"]").ClickAsync();
        await WaitForPathAsync(page, HandlerType);
        await WaitForPaneAsync(page, "type");
        (await page.EvaluateAsync<string?>("() => window.repoExplorerMarker")).ShouldBe("kept", "A tree click reloaded the page.");

        await page.GoBackAsync();
        await WaitForPathAsync(page, TodosSlice);
        await WaitForPaneAsync(page, "slice");
        await page.GoBackAsync();
        await WaitForPathAsync(page, ApplicationProject);
        await WaitForPaneAsync(page, "project");
        await page.GoForwardAsync();
        await WaitForPathAsync(page, TodosSlice);
        await WaitForPaneAsync(page, "slice");
        (await page.Locator("[data-qa=repo-explorer-node][aria-current=true]").GetAttributeAsync("data-node-key"))
          .ShouldBe("project:source/sample-application/sample-application.csproj|slice:Product:Todos");

        await page.Locator("[data-qa=repo-explorer-crumb][data-crumb=repository]").ClickAsync();
        await WaitForPathAsync(page, "");
        await WaitForPaneAsync(page, "overview");
        (await page.Locator("[data-qa=repo-explorer-node][aria-current=true]").CountAsync()).ShouldBe(0);
        (await page.EvaluateAsync<string?>("() => window.repoExplorerMarker")).ShouldBe("kept", "Back, Forward or a breadcrumb reloaded the page.");
      }
      finally
      {
        await page.Context.CloseAsync();
      }
    }

    public static async Task ColdRouteLink_Should_ShowTheRoutePaneWithItsChainAndOpenItsArea()
    {
      IPage page = await OpenAsync(GetTodoRoute, ColorScheme.Dark);
      try
      {
        await WaitForPaneAsync(page, "route");
        await AssertGetTodoRouteAsync(page);

        await page.ReloadAsync();
        await page.Locator("[data-qa=repo-explorer][data-interactive=true]").WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
        await WaitForPaneAsync(page, "route");
        new Uri(page.Url).AbsolutePath.ShouldBe("/repo-explorer/" + GetTodoRoute);
        await AssertGetTodoRouteAsync(page);
        await page.EvaluateAsync("() => { window.repoExplorerMarker = 'kept'; }");

        await page.Locator("[data-qa=repo-explorer-route-other-verbs] a").ClickAsync();
        await WaitForPathAsync(page, DeleteTodoRoute);
        await page.Locator("[data-qa=repo-explorer-route-pane][data-route=\"DELETE api/todos/{TodoId}\"]").WaitForAsync();
        (await page.Locator("[data-qa=repo-explorer-chain]").GetAttributeAsync("data-handler")).ShouldBe("false");
        (await page.Locator("[data-qa=repo-explorer-chain-no-handler]").CountAsync()).ShouldBe(1);
        (await page.Locator("[data-qa=repo-explorer-route-handler-missing]").TextContentAsync()).ShouldBe("No handler");
        (await page.Locator("[data-qa=repo-explorer-route][data-route=\"DELETE api/todos/{TodoId}\"] [data-qa=repo-explorer-route-no-handler]").CountAsync()).ShouldBe(1);
        (await page.Locator("[data-qa=repo-explorer-node][aria-current=true]").GetAttributeAsync("data-node-key") ?? "").ShouldStartWith("route:DELETE api/todos/{TodoId}|");

        await page.GoBackAsync();
        await WaitForPathAsync(page, GetTodoRoute);
        await page.Locator("[data-qa=repo-explorer-route-pane][data-route=\"GET api/todos/{TodoId}\"]").WaitForAsync();

        await page.Locator("[data-qa=repo-explorer-area][data-area=admin] > [data-qa=repo-explorer-area-row]").ClickAsync();
        await page.Locator("[data-qa=repo-explorer-area][data-area=admin][data-open=true]").WaitForAsync();
        new Uri(page.Url).AbsolutePath.ShouldBe("/repo-explorer/" + GetTodoRoute);
        (await page.Locator("[data-qa=repo-explorer-pane]").GetAttributeAsync("data-pane")).ShouldBe("route");

        await page.Locator("[data-qa=repo-explorer-chain-request-link]").ClickAsync();
        await WaitForPathAsync(page, "types/sample-features-todos-gettodo-query");
        await WaitForPaneAsync(page, "type");
        (await page.EvaluateAsync<string?>("() => window.repoExplorerMarker")).ShouldBe("kept", "A route link reloaded the page.");
      }
      finally
      {
        await page.Context.CloseAsync();
      }

      page = await OpenAsync("routes/post/api/todos", ColorScheme.Light);
      try
      {
        await page.Locator("[data-qa=repo-explorer-route-pane][data-route=\"POST api/todos\"]").WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
      }
      finally
      {
        await page.Context.CloseAsync();
      }

      page = await OpenAsync("routes/get/api-nope", ColorScheme.Light);
      try
      {
        await WaitForPaneAsync(page, "unknown");
        (await page.Locator("[data-qa=repo-explorer-unknown-message]").TextContentAsync()).ShouldBe("No GET route “api-nope” in this repository.");
      }
      finally
      {
        await page.Context.CloseAsync();
      }
    }

    public static async Task UnknownNode_Should_ShowAMessageAndLeaveTheTreeWorking()
    {
      IPage page = await OpenAsync("types/no-such-type", ColorScheme.Light);
      try
      {
        await WaitForPaneAsync(page, "unknown");
        (await page.Locator("[data-qa=repo-explorer-unknown-message]").TextContentAsync()).ShouldBe("No type “no-such-type” in this repository.");
        (await page.Locator("[data-qa=plugin-error]").CountAsync()).ShouldBe(0);

        await page.Locator("[data-qa=repo-explorer-node][data-node-key=\"project:source/sample-contracts/sample-contracts.csproj\"]").ClickAsync();
        await WaitForPathAsync(page, "projects/sample-contracts");
        await WaitForPaneAsync(page, "project");
        (await page.Locator("[data-qa=repo-explorer-project][data-project=sample-contracts]").GetAttributeAsync("data-open")).ShouldBe("true");
      }
      finally
      {
        await page.Context.CloseAsync();
      }
    }

    private static async Task AssertGetTodoRouteAsync(IPage page)
    {
      (await page.Locator("[data-qa=repo-explorer-pane-title]").TextContentAsync()).ShouldBe("GET api/todos/{TodoId}");
      (await page.Locator("[data-qa=repo-explorer-crumb]").AllTextContentsAsync()).ShouldBe(["sample-repository", "Routes", "todos", "GET api/todos/{TodoId}"]);
      (await page.Locator("[data-qa=repo-explorer-chain]").GetAttributeAsync("data-handler")).ShouldBe("true");
      (await page.Locator("[data-qa=repo-explorer-chain-request-link]").GetAttributeAsync("href")).ShouldBe("/repo-explorer/types/sample-features-todos-gettodo-query");
      (await page.Locator("[data-qa=repo-explorer-chain-handler-link]").GetAttributeAsync("href")).ShouldBe("/repo-explorer/" + HandlerType);
      (await page.Locator("[data-qa=repo-explorer-route-handler-location]").TextContentAsync() ?? "").ShouldStartWith("source/sample-application/todos-handlers.cs:");
      (await page.Locator("[data-qa=repo-explorer-route-other-verbs] [data-qa=repo-explorer-route-link]").AllAsync()).Count.ShouldBe(1);
      (await page.Locator("[data-qa=repo-explorer-route-other-verbs] [data-qa=repo-explorer-route-link]").GetAttributeAsync("data-route")).ShouldBe("DELETE api/todos/{TodoId}");
      (await page.Locator("[data-qa=repo-explorer-route-area-routes] [data-qa=repo-explorer-route-link]").GetAttributeAsync("data-route")).ShouldBe("POST api/todos");
      (await page.Locator("[data-qa=repo-explorer-route-count]").GetAttributeAsync("data-total")).ShouldBe("4");
      (await page.Locator("[data-qa=repo-explorer-area][data-area=todos]").GetAttributeAsync("data-open")).ShouldBe("true");
      (await page.Locator("[data-qa=repo-explorer-area][data-area=todos]").GetAttributeAsync("data-missing")).ShouldBe("1");
      (await page.Locator("[data-qa=repo-explorer-area][data-area=admin]").GetAttributeAsync("data-open")).ShouldBe("false");
      (await page.Locator("[data-qa=repo-explorer-node][aria-current=true]").GetAttributeAsync("data-node-key") ?? "").ShouldStartWith("route:GET api/todos/{TodoId}|");
    }

    private static async Task AssertTreeAsync(IPage page, string nodeKey, bool projectOpen, bool sliceOpen)
    {
      (await page.Locator("[data-qa=repo-explorer-node][aria-current=true]").GetAttributeAsync("data-node-key")).ShouldBe(nodeKey);
      (await page.Locator("[data-qa=repo-explorer-project][data-project=sample-application]").GetAttributeAsync("data-open")).ShouldBe(projectOpen ? "true" : "false");
      if (projectOpen)
      {
        (await page.Locator("[data-qa=repo-explorer-slice][data-key=\"project:source/sample-application/sample-application.csproj|slice:Product:Todos\"]").GetAttributeAsync("data-open"))
          .ShouldBe(sliceOpen ? "true" : "false");
      }
    }

    private static async Task<IPage> OpenAsync(string subPath, ColorScheme colorScheme)
    {
      IBrowserContext browserContext = await Browser!.NewContextAsync
      (
        new BrowserNewContextOptions { ViewportSize = new ViewportSize { Width = 1886, Height = 1030 }, ColorScheme = colorScheme }
      );
      IPage page = await browserContext.NewPageAsync();
      IResponse? response = await page.GotoAsync(new Uri(BaseUri!, "repo-explorer" + (subPath.Length > 0 ? "/" + subPath : "")).ToString());
      response.ShouldNotBeNull();
      response.Status.ShouldBe(200);
      await page.Locator("[data-qa=repo-explorer][data-interactive=true]").WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
      await WaitForMapAsync(page, "sample-repository");
      return page;
    }

    private static Task WaitForPaneAsync(IPage page, string pane) =>
      page.Locator($"[data-qa=repo-explorer-pane][data-pane={pane}]").WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });

    private static Task WaitForPathAsync(IPage page, string subPath) =>
      page.WaitForURLAsync(url => new Uri(url).AbsolutePath == "/repo-explorer" + (subPath.Length > 0 ? "/" + subPath : ""), new PageWaitForURLOptions { Timeout = 30_000 });

    private static Task WaitForMapAsync(IPage page, string repositoryName) =>
      page.Locator("[data-qa=repo-explorer-crumb][data-crumb=repository]")
        .Filter(new LocatorFilterOptions { HasText = repositoryName })
        .WaitForAsync(new LocatorWaitForOptions { Timeout = 300_000 });

    private static string FixturesRoot() => Path.Combine(RepoRoot(), "tests", "fixtures", "repo-explorer");

    private static async Task WaitForHostAsync()
    {
      using HttpClient httpClient = new() { BaseAddress = BaseUri, Timeout = TimeSpan.FromSeconds(5) };
      for (int attempt = 0; attempt < 120; attempt++)
      {
        if (HostRun!.IsCompleted)
        {
          CommandOutput commandOutput = await HostRun;
          throw new InvalidOperationException($"The standalone host exited early ({commandOutput.ExitCode}):\n{commandOutput.Combined}");
        }

        try
        {
          using HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(new Uri("_devtools/plugins", UriKind.Relative));
          if (httpResponseMessage.StatusCode == HttpStatusCode.OK)
          {
            return;
          }
        }
        catch (HttpRequestException)
        {
        }
        catch (TaskCanceledException)
        {
        }

        await Task.Delay(500);
      }

      throw new TimeoutException($"The standalone host did not answer on {BaseUri} within 60 seconds.");
    }

    private static int FreePort()
    {
      using TcpListener tcpListener = new(IPAddress.Loopback, 0);
      tcpListener.Start();
      return ((IPEndPoint)tcpListener.LocalEndpoint).Port;
    }

    private static string RepoRoot([CallerFilePath] string callerPath = "")
    {
      DirectoryInfo? directoryInfo = new FileInfo(callerPath).Directory;
      while (directoryInfo is not null && !File.Exists(Path.Combine(directoryInfo.FullName, "timewarp-dev-tools.slnx")))
      {
        directoryInfo = directoryInfo.Parent;
      }

      return directoryInfo?.FullName ?? throw new InvalidOperationException($"No timewarp-dev-tools.slnx above {callerPath}.");
    }
  }
}
