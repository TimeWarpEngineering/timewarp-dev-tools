#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:package TimeWarp.Amuru
#:package TimeWarp.Amuru.Tools
#:package Microsoft.Playwright
#:property PublishAot=false

#region Purpose
// Closed-box check of the Repo Explorer's Features by projects view in a real browser (task 027):
// the bar's view switch opens the matrix with no page reload and keeps the tree's selected row,
// Back returns to the slice the person came from and Forward to the matrix, and a matrix cell, a
// project header and a label header each open their pane, with Back returning to the matrix.
#endregion

#region Design
// The host setup is repo-explorer-deep-links.browser.cs's: restore the Repo Explorer fixture, build
// the standalone host (Release), start it on a free loopback port with RepoExplorer__RepositoryRoot
// set to the fixture, install Chromium; each test opens a new browser context. The fixture has two
// projects, sample-application and sample-contracts, which share the Todos and Admin.Roles labels,
// so a label spans both columns. "No page reload" is a value stored on window before the clicks and
// read after them: a document load would drop it. The map is in once the bar prints its summary
// beside the fixture's root: a cold matrix link has no breadcrumbs to wait on.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace RepoExplorerMatrixBrowser_
{
  using System.Net;
  using System.Net.Sockets;
  using Microsoft.Playwright;
  using TimeWarp.Amuru;

  [TestTag("ClosedBox")]
  [Timeout(900_000)]
  public class MatrixBrowser_Given_
  {
    private const string TodosSlice = "projects/sample-application/slices/todos";
    private const string TodosSliceKey = "project:source/sample-application/sample-application.csproj|slice:Product:Todos";
    private static CancellationTokenSource? HostCancellationTokenSource;
    private static Task<CommandOutput>? HostRun;
    private static Uri? BaseUri;
    private static IPlaywright? Playwright;
    private static IBrowser? Browser;

    [ModuleInitializer]
    internal static void Register() => RegisterTests<MatrixBrowser_Given_>();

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

    public static async Task ViewSwitch_Should_OpenTheMatrixKeepTheSelectionAndBackShouldReturn()
    {
      IPage page = await OpenAsync(TodosSlice, ColorScheme.Dark);
      try
      {
        await WaitForPaneAsync(page, "slice");
        (await page.Locator("[data-qa=repo-explorer-node][aria-current=true]").GetAttributeAsync("data-node-key")).ShouldBe(TodosSliceKey);
        await page.EvaluateAsync("() => { window.repoExplorerMarker = 'kept'; }");

        await page.Locator("[data-qa=repo-explorer-view-matrix]").ClickAsync();
        await WaitForPathAsync(page, "matrix");
        await WaitForMatrixAsync(page);
        (await page.Locator("[data-qa=repo-explorer-view-matrix]").GetAttributeAsync("aria-current")).ShouldBe("page");
        (await page.Locator("[data-qa=repo-explorer-node][aria-current=true]").GetAttributeAsync("data-node-key")).ShouldBe(TodosSliceKey);
        (await page.Locator("[data-qa=repo-explorer-view-detail]").GetAttributeAsync("href")).ShouldBe("/repo-explorer/" + TodosSlice);
        (await page.Locator("[data-qa=repo-explorer-matrix-project]").EvaluateAllAsync<string[]>("elements => elements.map(element => element.dataset.project)"))
          .ShouldBe(["sample-application", "sample-contracts"]);
        string[] labels = await page.Locator("[data-qa=repo-explorer-matrix-row]").EvaluateAllAsync<string[]>("elements => elements.map(element => element.dataset.label)");
        labels.ShouldContain("Todos");
        labels.ShouldContain("Admin.Roles");
        labels[^1].ShouldBe("Outside slices");
        (await page.Locator("[data-qa=repo-explorer-matrix-row][data-label=Todos] [data-qa=repo-explorer-matrix-cell] a").CountAsync()).ShouldBe(2);

        await page.GoBackAsync();
        await WaitForPathAsync(page, TodosSlice);
        await WaitForPaneAsync(page, "slice");
        (await page.Locator("[data-qa=repo-explorer-node][aria-current=true]").GetAttributeAsync("data-node-key")).ShouldBe(TodosSliceKey);
        (await page.Locator("[data-qa=repo-explorer-matrix-view]").CountAsync()).ShouldBe(0);

        await page.GoForwardAsync();
        await WaitForPathAsync(page, "matrix");
        await WaitForMatrixAsync(page);

        await page.Locator("[data-qa=repo-explorer-view-detail]").ClickAsync();
        await WaitForPathAsync(page, TodosSlice);
        await WaitForPaneAsync(page, "slice");
        (await page.EvaluateAsync<string?>("() => window.repoExplorerMarker")).ShouldBe("kept");
        (await page.Locator("[data-qa=plugin-error]").CountAsync()).ShouldBe(0);
      }
      finally
      {
        await page.Context.CloseAsync();
      }
    }

    public static async Task MatrixLinks_Should_OpenTheSliceProjectAndLabelPanes()
    {
      IPage page = await OpenAsync("matrix", ColorScheme.Light);
      try
      {
        await WaitForMatrixAsync(page);
        (await page.Locator("[data-qa=repo-explorer-node][aria-current=true]").CountAsync()).ShouldBe(0);
        await page.EvaluateAsync("() => { window.repoExplorerMarker = 'kept'; }");

        await page.Locator("[data-qa=repo-explorer-matrix-row][data-label=Todos] [data-qa=repo-explorer-matrix-cell][data-project=sample-contracts] a").ClickAsync();
        await WaitForPathAsync(page, "projects/sample-contracts/slices/todos");
        await WaitForPaneAsync(page, "slice");
        (await page.Locator("[data-qa=repo-explorer-crumb]").AllTextContentsAsync()).ShouldBe(["sample-repository", "sample-contracts", "Todos"]);
        (await page.Locator("[data-qa=repo-explorer-node][aria-current=true]").GetAttributeAsync("data-node-key"))
          .ShouldBe("project:source/sample-contracts/sample-contracts.csproj|slice:Product:Todos");

        await page.GoBackAsync();
        await WaitForPathAsync(page, "matrix");
        await WaitForMatrixAsync(page);

        await page.Locator("[data-qa=repo-explorer-matrix-project][data-project=sample-application] a").ClickAsync();
        await WaitForPathAsync(page, "projects/sample-application");
        await WaitForPaneAsync(page, "project");

        await page.GoBackAsync();
        await WaitForMatrixAsync(page);

        await page.Locator("[data-qa=repo-explorer-matrix-row][data-label=\"Admin.Roles\"] [data-qa=repo-explorer-matrix-label]").ClickAsync();
        await WaitForPathAsync(page, "labels/admin-roles");
        await WaitForPaneAsync(page, "label");
        (await page.Locator("[data-qa=repo-explorer-label-slice]").EvaluateAllAsync<string[]>("elements => elements.map(element => element.dataset.project)"))
          .ShouldBe(["sample-application", "sample-contracts"]);

        await page.Locator("[data-qa=repo-explorer-crumb][data-crumb=matrix]").ClickAsync();
        await WaitForPathAsync(page, "matrix");
        await WaitForMatrixAsync(page);
        (await page.EvaluateAsync<string?>("() => window.repoExplorerMarker")).ShouldBe("kept");
        (await page.Locator("[data-qa=plugin-error]").CountAsync()).ShouldBe(0);
      }
      finally
      {
        await page.Context.CloseAsync();
      }
    }

    private static Task WaitForMatrixAsync(IPage page) =>
      page.Locator("[data-qa=repo-explorer-matrix]").WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });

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
      page.Locator("[data-qa=repo-explorer-root]")
        .Filter(new LocatorFilterOptions { HasText = repositoryName })
        .Locator("xpath=..").Locator("[data-qa=repo-explorer-summary]")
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
