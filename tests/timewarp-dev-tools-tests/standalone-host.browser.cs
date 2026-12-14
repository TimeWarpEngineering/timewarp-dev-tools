#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:package TimeWarp.Amuru
#:package TimeWarp.Amuru.Tools
#:package Microsoft.Playwright
#:property PublishAot=false

#region Purpose
// Closed-box check: the standalone host starts with no AppHost, serves GET /_devtools/plugins with
// the Repo Explorer then About (no Diagrams: its drawings come from domain providers), and the shell loads in a real browser and goes interactive.
#endregion

#region Design
// SetupOnce builds the host (Release), starts it with dotnet run --no-build on a free loopback port
// in Development (so the static web assets manifest serves _framework and _content), waits for the
// plugins endpoint, restores the Repo Explorer fixture, and installs Chromium for Playwright (a no-op
// when it is already installed). Chromium runs without Playwright's --hide-scrollbars default, so a
// scroll bar takes width the way it does in a desktop browser.
// The host gets an empty RepoExplorer__RepositoryRoot, so the run matches `dotnet run --project`
// with no configured path: `/` opens the Repo Explorer and shows its missing-path message and the
// chooser, not the shell's error panel, and About still renders at /about.
// The chosen repository is held by the host for every page, and Jaribu runs the tests in the order
// they are declared. The tests that read the unconfigured page come first; the tests that open a
// repository come after them and each opens the one it checks. The scroll test opens this
// repository (its map is several screens tall) at 1886 by 1030 in the dark theme, then loads the
// page again in the light theme without opening anything, which shows the choice survives a reload.
// FluentUI drops body[data-theme] in light mode; the tokens' light values are the default, so a
// missing attribute is the light theme. It turns the mouse wheel over the content area: on a layout where the body clips the page the
// wheel moves nothing and the last project stays below the window.
// The process runs under Amuru; cancelling its token stops it in CleanUpOnce, and
// OperationCanceledException from that wait is the stop. A connection failure or a timeout while
// polling the plugins endpoint means the host is not listening yet. The theme check waits for
// the theme switch label to change after a click. The first click can land with the circuit still
// down, so the click is repeated while the label stays the same. That wait needs the server
// circuit, so it proves the page went interactive and not only that HTML arrived. The Repo Explorer
// tests wait for data-interactive="true" on the page instead, so they do not change the theme.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace StandaloneHost_
{
  using System.Net;
  using System.Net.Sockets;
  using System.Text.Json;
  using Microsoft.Playwright;
  using TimeWarp.Amuru;

  [TestTag("ClosedBox")]
  [Timeout(600_000)]
  public class Browser_Given_
  {
    private const int ViewportWidth = 1886;
    private const int ViewportHeight = 1030;
    private static CancellationTokenSource? HostCancellationTokenSource;
    private static Task<CommandOutput>? HostRun;
    private static Uri? BaseUri;
    private static IPlaywright? Playwright;
    private static IBrowser? Browser;

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Browser_Given_>();

    public static async Task SetupOnce()
    {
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
        .WithEnvironmentVariable("RepoExplorer__RepositoryRoot", "")
        .WithNoValidation()
        .CaptureAsync(HostCancellationTokenSource.Token);

      await WaitForHostAsync();

      CommandOutput restoreCommandOutput = await DotNet.Restore()
        .WithProject(Path.Combine(FixturesRoot(), "sample-repository", "sample-repository.slnx"))
        .WithNoValidation()
        .CaptureAsync();
      restoreCommandOutput.Success.ShouldBeTrue(restoreCommandOutput.Combined);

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

    public static async Task PluginsEndpoint_Should_ListRepoExplorerThenAbout()
    {
      using HttpClient httpClient = new() { BaseAddress = BaseUri };

      string json = await httpClient.GetStringAsync(new Uri("_devtools/plugins", UriKind.Relative));
      using JsonDocument jsonDocument = JsonDocument.Parse(json);
      string?[] ids = [.. jsonDocument.RootElement.GetProperty("plugins").EnumerateArray().Select(plugin => plugin.GetProperty("id").GetString())];

      ids.ShouldBe(["repo-explorer", "about"]);
      json.ShouldContain("\"shellVersion\"");
    }

    public static async Task RootPage_Should_ShowTheMissingPathMessageAndTheChooser()
    {
      using HttpClient httpClient = new() { BaseAddress = BaseUri };

      string html = await httpClient.GetStringAsync(new Uri("/", UriKind.Relative));

      html.ShouldContain("aria-current=\"page\" data-plugin-id=\"repo-explorer\"");
      html.ShouldContain("data-qa=\"repo-explorer-message\"");
      html.ShouldContain("No repository is configured.");
      html.ShouldContain("data-qa=\"repo-explorer-chooser\"");
      html.ShouldContain("data-qa=\"repo-explorer-path\"");
      html.ShouldContain("data-qa=\"repo-explorer-browse\"");
      html.ShouldNotContain("data-qa=\"plugin-error\"");
    }

    public static async Task ShellPage_Should_LoadAndGoInteractive()
    {
      IPage page = await Browser!.NewPageAsync();
      try
      {
        IResponse? response = await page.GotoAsync(new Uri(BaseUri!, "about").ToString());
        response.ShouldNotBeNull();
        response.Status.ShouldBe(200);

        (await page.Locator("[data-qa=product-name]").TextContentAsync()).ShouldBe("TimeWarp DevTools");
        (await page.Locator("[data-qa=plugin-nav] a[data-plugin-id=repo-explorer]").CountAsync()).ShouldBe(1);
        (await page.Locator("[data-qa=plugin-nav] a[data-plugin-id=diagrams]").CountAsync()).ShouldBe(0);
        (await page.Locator("[data-qa=plugin-nav] a[data-plugin-id=about]").CountAsync()).ShouldBe(1);
        (await page.Locator("[data-qa=about-plugins] tr[data-plugin-id=repo-explorer]").CountAsync()).ShouldBe(1);
        (await page.Locator("[data-qa=about-plugins] tr[data-plugin-id=about]").CountAsync()).ShouldBe(1);

        ILocator themeSwitchLocator = page.Locator("[data-qa=theme-switch]");
        string before = (await themeSwitchLocator.TextContentAsync() ?? "").Trim();
        await page.WaitForFunctionAsync("() => window.Blazor !== undefined");
        await ClickUntilChangedAsync(page, themeSwitchLocator, before);
      }
      finally
      {
        await page.CloseAsync();
      }
    }

    public static async Task TypedMissingPath_Should_ShowTheMessageAndKeepTheChooser()
    {
      IPage page = await OpenRepoExplorerAsync(ColorScheme.Light);
      try
      {
        string missing = Path.Combine(Path.GetTempPath(), "repo-explorer-missing-" + Guid.NewGuid().ToString("N"));
        ILocator pathLocator = page.Locator("[data-qa=repo-explorer-path]");
        await pathLocator.FillAsync(missing);
        await pathLocator.PressAsync("Enter");

        ILocator messageLocator = page.Locator("[data-qa=repo-explorer-message]");
        await messageLocator.Filter(new LocatorFilterOptions { HasText = "does not exist" }).WaitForAsync();
        (await messageLocator.TextContentAsync() ?? "").ShouldContain(missing);
        (await pathLocator.IsEnabledAsync()).ShouldBeTrue();
        (await page.Locator("[data-qa=repo-explorer-open]").IsEnabledAsync()).ShouldBeTrue();

        await page.Locator("[data-qa=repo-explorer-browse]").ClickAsync();
        await page.Locator("[data-qa=repo-explorer-browser]").WaitForAsync();
        (await page.Locator("[data-qa=repo-explorer-browse-path]").TextContentAsync())
          .ShouldBe(Path.TrimEndingDirectorySeparator(Path.GetTempPath()));
      }
      finally
      {
        await page.Context.CloseAsync();
      }
    }

    public static async Task BrowseControl_Should_WalkIntoAFolderAndPickIt()
    {
      IPage page = await OpenRepoExplorerAsync(ColorScheme.Light);
      try
      {
        string fixturesRoot = FixturesRoot();
        await page.Locator("[data-qa=repo-explorer-path]").FillAsync(fixturesRoot);
        await page.Locator("[data-qa=repo-explorer-browse]").ClickAsync();
        await WaitForFolderAsync(page, fixturesRoot);

        (await FolderNamesAsync(page)).ShouldBe(["browse", "sample-repository"]);
        (await page.Locator("[data-qa=repo-explorer-folder][data-folder=browse]").GetAttributeAsync("data-slnx")).ShouldBe("false");
        (await page.Locator("[data-qa=repo-explorer-folder][data-folder=sample-repository]").GetAttributeAsync("data-slnx")).ShouldBe("true");

        string browseFolder = Path.Combine(fixturesRoot, "browse");
        await page.Locator("[data-qa=repo-explorer-folder][data-folder=browse] .folder-name").ClickAsync();
        await WaitForFolderAsync(page, browseFolder);
        (await FolderNamesAsync(page)).ShouldBe(["without-solution"]);

        string withoutSolution = Path.Combine(browseFolder, "without-solution");
        await page.Locator("[data-qa=repo-explorer-folder][data-folder=without-solution] .folder-name").ClickAsync();
        await WaitForFolderAsync(page, withoutSolution);
        await page.Locator("[data-qa=repo-explorer-pick]").ClickAsync();
        await page.Locator("[data-qa=repo-explorer-message]")
          .Filter(new LocatorFilterOptions { HasText = "No .slnx file at the repository root" })
          .WaitForAsync();
        (await page.Locator("[data-qa=repo-explorer-browser]").CountAsync()).ShouldBe(0);
        (await page.Locator("[data-qa=repo-explorer-path]").InputValueAsync()).ShouldBe(withoutSolution);
        (await page.Locator("[data-qa=repo-explorer-path]").IsEnabledAsync()).ShouldBeTrue();

        await page.Locator("[data-qa=repo-explorer-browse]").ClickAsync();
        await WaitForFolderAsync(page, withoutSolution);
        await page.Locator("[data-qa=repo-explorer-browse-up]").ClickAsync();
        await WaitForFolderAsync(page, browseFolder);
        await page.Locator("[data-qa=repo-explorer-browse-up]").ClickAsync();
        await WaitForFolderAsync(page, fixturesRoot);
        await page.Locator("[data-qa=repo-explorer-folder][data-folder=sample-repository] .folder-name").ClickAsync();
        await WaitForFolderAsync(page, Path.Combine(fixturesRoot, "sample-repository"));
        await page.Locator("[data-qa=repo-explorer-pick]").ClickAsync();

        await WaitForMapAsync(page, "sample-repository.slnx");
        (await page.Locator("[data-qa=repo-explorer-project]").CountAsync()).ShouldBe(2);
      }
      finally
      {
        await page.Context.CloseAsync();
      }
    }

    public static async Task ShellContent_Should_ScrollWithHeaderAndNavigationInPlace()
    {
      string repositoryRoot = RepoRoot();
      IPage darkPage = await OpenRepoExplorerAsync(ColorScheme.Dark);
      try
      {
        ILocator pathLocator = darkPage.Locator("[data-qa=repo-explorer-path]");
        await pathLocator.FillAsync(repositoryRoot);
        await darkPage.Locator("[data-qa=repo-explorer-open]").ClickAsync();
        await WaitForMapAsync(darkPage, "timewarp-dev-tools.slnx");
        await AssertContentScrollsAsync(darkPage, "dark");
      }
      finally
      {
        await darkPage.Context.CloseAsync();
      }

      IPage lightPage = await OpenRepoExplorerAsync(ColorScheme.Light);
      try
      {
        await WaitForMapAsync(lightPage, "timewarp-dev-tools.slnx");
        (await lightPage.Locator("[data-qa=repo-explorer-path]").InputValueAsync()).ShouldBe(repositoryRoot);
        await AssertContentScrollsAsync(lightPage, "light");
      }
      finally
      {
        await lightPage.Context.CloseAsync();
      }
    }

    private static async Task AssertContentScrollsAsync(IPage page, string theme)
    {
      const string MetricsScript = """
        () => {
          const content = document.querySelector('.devtools-content');
          const style = getComputedStyle(content);
          return {
            theme: document.body.dataset.theme,
            colorScheme: style.colorScheme,
            overflowY: style.overflowY,
            clientHeight: content.clientHeight,
            scrollHeight: content.scrollHeight,
            scrollbarWidth: content.offsetWidth - content.clientWidth,
            documentScrollHeight: document.scrollingElement.scrollHeight,
            innerHeight: window.innerHeight
          };
        }
        """;
      JsonElement metrics = await page.EvaluateAsync<JsonElement>(MetricsScript);
      (metrics.GetProperty("theme").GetString() ?? "light").ShouldBe(theme);
      metrics.GetProperty("colorScheme").GetString().ShouldBe(theme);
      metrics.GetProperty("overflowY").GetString().ShouldBe("auto");
      metrics.GetProperty("scrollHeight").GetInt32()
        .ShouldBeGreaterThan(metrics.GetProperty("clientHeight").GetInt32(), "The content area does not scroll: it grew to fit the page.");
      metrics.GetProperty("scrollbarWidth").GetInt32().ShouldBeGreaterThan(0, "The content area shows no scroll bar.");
      metrics.GetProperty("documentScrollHeight").GetInt32()
        .ShouldBeLessThanOrEqualTo(metrics.GetProperty("innerHeight").GetInt32(), "The shell is taller than the window.");

      ILocator lastProjectLocator = page.Locator("[data-qa=repo-explorer-project]").Last;
      await page.Mouse.MoveAsync(1000, 600);
      LocatorBoundingBoxResult? lastProjectLocatorBoundingBoxResult = null;
      for (int attempt = 0; attempt < 40; attempt++)
      {
        await page.Mouse.WheelAsync(0, 1500);
        await page.WaitForTimeoutAsync(100);
        lastProjectLocatorBoundingBoxResult = await lastProjectLocator.BoundingBoxAsync();
        if (lastProjectLocatorBoundingBoxResult is not null && lastProjectLocatorBoundingBoxResult.Y + lastProjectLocatorBoundingBoxResult.Height <= ViewportHeight)
        {
          break;
        }
      }

      lastProjectLocatorBoundingBoxResult.ShouldNotBeNull();
      (lastProjectLocatorBoundingBoxResult.Y + lastProjectLocatorBoundingBoxResult.Height).ShouldBeLessThanOrEqualTo(ViewportHeight, "The mouse wheel did not bring the last project into the window.");

      LocatorBoundingBoxResult? headerLocatorBoundingBoxResult = await page.Locator(".devtools-header").BoundingBoxAsync();
      LocatorBoundingBoxResult? navLocatorBoundingBoxResult = await page.Locator("[data-qa=plugin-nav]").BoundingBoxAsync();
      headerLocatorBoundingBoxResult.ShouldNotBeNull();
      navLocatorBoundingBoxResult.ShouldNotBeNull();
      headerLocatorBoundingBoxResult.Y.ShouldBe(0);
      navLocatorBoundingBoxResult.Y.ShouldBe(headerLocatorBoundingBoxResult.Height);
      (await page.Locator("[data-qa=plugin-nav] a[data-plugin-id=repo-explorer]").IsVisibleAsync()).ShouldBeTrue();
    }

    private static async Task<IPage> OpenRepoExplorerAsync(ColorScheme colorScheme)
    {
      IBrowserContext browserContext = await Browser!.NewContextAsync
      (
        new BrowserNewContextOptions
        {
          ViewportSize = new ViewportSize { Width = ViewportWidth, Height = ViewportHeight },
          ColorScheme = colorScheme
        }
      );
      IPage page = await browserContext.NewPageAsync();
      IResponse? response = await page.GotoAsync(new Uri(BaseUri!, "repo-explorer").ToString());
      response.ShouldNotBeNull();
      response.Status.ShouldBe(200);
      await page.Locator("[data-qa=repo-explorer][data-interactive=true]").WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
      return page;
    }

    private static Task WaitForFolderAsync(IPage page, string folderPath) =>
      page.Locator($"[data-qa=repo-explorer-browser][data-folder=\"{folderPath}\"]").WaitForAsync();

    private static async Task<string[]> FolderNamesAsync(IPage page)
    {
      IReadOnlyList<ILocator> folderLocators = await page.Locator("[data-qa=repo-explorer-folder]").AllAsync();
      List<string> names = [];
      foreach (ILocator folderLocator in folderLocators)
      {
        names.Add(await folderLocator.GetAttributeAsync("data-folder") ?? "");
      }

      return [.. names];
    }

    private static Task WaitForMapAsync(IPage page, string solutionFileName) =>
      page.Locator("[data-qa=repo-explorer-source]")
        .Filter(new LocatorFilterOptions { HasText = solutionFileName })
        .WaitForAsync(new LocatorWaitForOptions { Timeout = 300_000 });

    private static string FixturesRoot() => Path.Combine(RepoRoot(), "tests", "fixtures", "repo-explorer");

    private static async Task ClickUntilChangedAsync(IPage page, ILocator themeSwitchLocator, string before)
    {
      for (int attempt = 0; attempt < 30; attempt++)
      {
        await themeSwitchLocator.ClickAsync();
        await page.WaitForTimeoutAsync(500);
        string now = (await themeSwitchLocator.TextContentAsync() ?? "").Trim();
        if (!string.Equals(now, before, StringComparison.Ordinal))
        {
          now.ShouldStartWith("Theme: ");
          return;
        }
      }

      throw new InvalidOperationException($"The theme switch stayed '{before}': the page did not go interactive.");
    }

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
