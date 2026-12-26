#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:package TimeWarp.Amuru
#:package TimeWarp.Amuru.Tools
#:package Microsoft.Playwright
#:project $(TestsDirectory)timewarp-dev-tools-test-support/timewarp-dev-tools-test-support.csproj
#:property PublishAot=false

#region Purpose
// Closed-box check of the Repo Explorer jump box in a real browser (task 025): Ctrl+K and Cmd+K
// open it from anywhere on the page with the query focused, Escape closes it and gives focus back,
// a search ranks an exact name and capital initials first, Enter opens the highlighted result as
// the tree selection and its URL with no page reload, and Back returns to the previous pane.
#endregion

#region Design
// The host setup is repo-explorer-deep-links.browser.cs's: restore the Repo Explorer fixture, build
// the standalone host (Release), start it on a free loopback port with RepoExplorer__RepositoryRoot
// set to the fixture, install Chromium. The keys are real key presses (page.Keyboard), so the
// shortcut goes through repo-explorer-jump.js's document listener as a person's would. "No page
// reload" is a value stored on window before Enter and read after it. OpenAsync waits for the jump
// root's data-shortcut="ready" (repo-explorer-jump.js attached its listener) before any key: the
// map can be on screen before the first render's module import has attached the shortcut, and a
// Ctrl+K pressed then is lost (a CI flake). Back waits for the URL, not for a load event (a
// client-side history move fires none; the flake task 023 recorded), so WaitForPathAsync polls
// location.pathname.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace RepoExplorerJumpBrowser_
{
  using System.Net;
  using System.Net.Sockets;
  using Microsoft.Playwright;
  using static TimeWarp.DevTools.TestSupport.BrowserWaits;
  using TimeWarp.Amuru;

  [TestTag("ClosedBox")]
  [Timeout(900_000)]
  public class Browser_Given_
  {
    private const string HandlerType = "types/sample-features-todos-application-gettodohandler";
    private const string HandlerKey = "type:type-sample-features-todos-application-gettodohandler";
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

    public static async Task Shortcut_Should_OpenTheBoxAndEscapeShouldGiveFocusBack()
    {
      IPage page = await OpenAsync("", ColorScheme.Dark);
      try
      {
        await WaitForPaneAsync(page, "overview");
        await page.Locator("[data-qa=repo-explorer-change]").ClickAsync();
        await WaitForFocusAsync(page, "repo-explorer-path");
        await page.Keyboard.PressAsync("Escape");
        await WaitForFocusAsync(page, "repo-explorer-change");

        ILocator filterLocator = page.Locator("[data-qa=repo-explorer-filter]");
        await filterLocator.FocusAsync();

        await page.Keyboard.PressAsync("Control+K");
        await page.Locator("[data-qa=repo-explorer-jump]").WaitForAsync(new LocatorWaitForOptions { Timeout = 10_000 });
        await WaitForFocusAsync(page, "repo-explorer-jump-input");
        (await page.Locator("[data-qa=repo-explorer-jump]").GetAttributeAsync("aria-modal")).ShouldBe("true");

        await page.Locator("[data-qa=repo-explorer-jump-scope]").First.FocusAsync();
        await page.Keyboard.PressAsync("/");
        await WaitForFocusAsync(page, "repo-explorer-jump-scope");
        await page.Keyboard.PressAsync("Escape");
        await page.Locator("[data-qa=repo-explorer-jump]").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 10_000 });
        await WaitForFocusAsync(page, "repo-explorer-filter");

        await page.Locator("[data-qa=repo-explorer-reload]").FocusAsync();
        await page.Keyboard.PressAsync("Meta+K");
        await WaitForFocusAsync(page, "repo-explorer-jump-input");
        await page.Keyboard.PressAsync("Escape");
        await page.Locator("[data-qa=repo-explorer-jump]").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 10_000 });
        await WaitForFocusAsync(page, "repo-explorer-reload");
        new Uri(page.Url).AbsolutePath.ShouldBe("/repo-explorer");
      }
      finally
      {
        await page.Context.CloseAsync();
      }
    }

    public static async Task Search_Should_RankOpenTheHitOnEnterAndBackShouldReturn()
    {
      IPage page = await OpenAsync("", ColorScheme.Light);
      try
      {
        await WaitForPaneAsync(page, "overview");
        await page.EvaluateAsync("() => { window.repoExplorerMarker = 'kept'; }");

        await page.Keyboard.PressAsync("Control+K");
        await WaitForFocusAsync(page, "repo-explorer-jump-input");
        await page.Keyboard.TypeAsync("GTH");
        ILocator firstResultLocator = page.Locator("[data-qa=repo-explorer-jump-result]").First;
        await Assertions.Expect(firstResultLocator).ToHaveAttributeAsync("data-name", "GetTodoHandler");
        (await firstResultLocator.GetAttributeAsync("data-match")).ShouldBe("initials");

        await page.Keyboard.PressAsync("Control+A");
        await page.Keyboard.TypeAsync("gettodohandler");
        await Assertions.Expect(firstResultLocator).ToHaveAttributeAsync("data-match", "exact");
        (await firstResultLocator.GetAttributeAsync("data-name")).ShouldBe("GetTodoHandler");
        (await page.Locator("[data-qa=repo-explorer-jump-preview-location]").TextContentAsync() ?? "").ShouldStartWith("source/sample-application/todos-handlers.cs:");
        (await page.Locator("[data-qa=repo-explorer-jump-preview-where]").TextContentAsync()).ShouldBe("sample-application › Todos");

        await page.Keyboard.PressAsync("Control+A");
        await page.Keyboard.TypeAsync("todo");
        await Assertions.Expect(page.Locator("[data-qa=repo-explorer-jump-scope][data-kind=route]")).Not.ToHaveAttributeAsync("data-count", "0");
        await page.Locator("[data-qa=repo-explorer-jump-scope][data-kind=type]").ClickAsync();
        await Assertions.Expect(page.Locator("[data-qa=repo-explorer-jump-result][data-kind=type]")).ToHaveCountAsync(0);
        (await page.Locator("[data-qa=repo-explorer-jump-result]").CountAsync()).ShouldBeGreaterThan(0);
        ILocator queryLocator = page.Locator("[data-qa=repo-explorer-jump-input]");
        await queryLocator.FillAsync("Get");
        await page.Locator("[data-qa=repo-explorer-jump-scope][data-kind=type]").ClickAsync();
        await WaitForFocusAsync(page, "repo-explorer-jump-input");
        await page.Keyboard.TypeAsync("Todo");
        await Assertions.Expect(queryLocator).ToHaveValueAsync("GetTodo");
        await page.Keyboard.TypeAsync("Handler");
        await Assertions.Expect(firstResultLocator).ToHaveAttributeAsync("data-match", "exact");

        await page.Keyboard.PressAsync("Enter");
        await WaitForPathAsync(page, "/repo-explorer/" + HandlerType);
        await WaitForPaneAsync(page, "type");
        await page.Locator("[data-qa=repo-explorer-jump]").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 10_000 });
        await Assertions.Expect(page.Locator("[data-qa=repo-explorer-node][aria-current=true]")).ToHaveAttributeAsync("data-node-key", HandlerKey);
        (await page.Locator("[data-qa=repo-explorer-project][data-project=sample-application]").GetAttributeAsync("data-open")).ShouldBe("true");
        (await page.EvaluateAsync<string?>("() => window.repoExplorerMarker")).ShouldBe("kept", "Enter in the jump box reloaded the page.");

        ILocator selectedLocator = page.Locator("[data-qa=repo-explorer-node][aria-current=true]");
        await selectedLocator.PressAsync("ArrowLeft");
        await Assertions.Expect(page.Locator("[data-qa=repo-explorer-slice] [data-row-key]:focus")).ToHaveCountAsync(1);
        await page.Keyboard.PressAsync("ArrowLeft");
        await Assertions.Expect(selectedLocator).ToHaveCountAsync(0);
        await page.EvaluateAsync("() => delete document.querySelector('[data-qa=repo-explorer-sidebar]').dataset.revealed");
        await page.Keyboard.PressAsync("Control+K");
        await WaitForFocusAsync(page, "repo-explorer-jump-input");
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(selectedLocator).ToHaveAttributeAsync("data-node-key", HandlerKey);
        await Assertions.Expect(page.Locator("[data-qa=repo-explorer-sidebar]")).ToHaveAttributeAsync("data-revealed", HandlerKey);

        await GoBackToAsync(page, "/repo-explorer");
        await WaitForPaneAsync(page, "overview");
        (await page.Locator("[data-qa=repo-explorer-node][aria-current=true]").CountAsync()).ShouldBe(0);

        await GoForwardToAsync(page, "/repo-explorer/" + HandlerType);
        await WaitForPaneAsync(page, "type");
        (await page.EvaluateAsync<string?>("() => window.repoExplorerMarker")).ShouldBe("kept", "Back or Forward reloaded the page.");
      }
      finally
      {
        await page.Context.CloseAsync();
      }
    }

    private static Task WaitForFocusAsync(IPage page, string dataQa) =>
      page.WaitForFunctionAsync
      (
        "dataQa => document.activeElement && document.activeElement.dataset && document.activeElement.dataset.qa === dataQa",
        dataQa,
        new PageWaitForFunctionOptions { Timeout = 10_000 }
      );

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
      await page.Locator("[data-qa=repo-explorer-jump-root][data-shortcut=ready]").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Attached, Timeout = 30_000 });
      return page;
    }

    private static Task WaitForPaneAsync(IPage page, string pane) =>
      page.Locator($"[data-qa=repo-explorer-pane][data-pane={pane}]").WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });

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
