#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:package TimeWarp.Amuru
#:package TimeWarp.Amuru.Tools
#:package Microsoft.Playwright
#:property PublishAot=false

#region Purpose
// Closed-box check of the Diagrams page layout in a real browser on a repository with many models
// (task 015): the sidebar list scrolls on its own while the shell content does not, a click on the
// last item keeps the drawing inside the browser viewport with no scroll-back, Show source stacks
// the source under the diagram at full width, the drawing refits to the smaller stage, a long source
// line scrolls sideways instead of being clipped, and Hide list widens the diagram column. Both themes.
#endregion

#region Design
// SetupOnce copies tests/fixtures/diagrams/many-repository (45 catalog entries, 8 of them test models
// the sidebar hides by default) to a temporary folder, restores it (no package, so no network),
// builds the Diagrams test host (Release; the standalone host no longer adds Diagrams), and starts it on a free loopback port with
// Diagrams__RepositoryRoot set to the copy. RepoExplorer__RepositoryRoot is empty so the Repo
// Explorer reads nothing. Chromium runs headless at 1280 x 800, a laptop window with vertical tabs,
// so the list is far taller than the page. Geometry is read with getBoundingClientRect in one
// evaluate per check. When DIAGRAMS_EVIDENCE_DIRECTORY is set, the dark and light runs save
// screenshots there (the task's evidence); otherwise nothing is written. The stage refits on a
// ResizeObserver callback, so the drawing-inside-the-stage check waits for it to settle. The process runs under
// Amuru; cancelling its token stops it in CleanUpOnce.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace DiagramsLayout_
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
    private const int ViewportWidth = 1280;
    private const int ViewportHeight = 800;
    private static CancellationTokenSource? HostCancellationTokenSource;
    private static Task<CommandOutput>? HostRun;
    private static Uri? BaseUri;
    private static IPlaywright? Playwright;
    private static IBrowser? Browser;
    private static string FixtureCopy = "";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Browser_Given_>();

    public static async Task SetupOnce()
    {
      FixtureCopy = Path.Combine(Path.GetTempPath(), "diagrams-layout-" + Guid.NewGuid().ToString("N"));
      string fixture = Path.Combine(RepoRoot(), "tests", "fixtures", "diagrams", "many-repository");
      foreach (string file in Directory.GetFiles(fixture, "*", SearchOption.AllDirectories).Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)))
      {
        string target = Path.Combine(FixtureCopy, Path.GetRelativePath(fixture, file));
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(file, target);
      }

      CommandOutput restoreCommandOutput = await DotNet.Restore()
        .WithProject(Path.Combine(FixtureCopy, "many-repository.slnx"))
        .WithNoValidation()
        .CaptureAsync();
      restoreCommandOutput.Success.ShouldBeTrue(restoreCommandOutput.Combined);

      string hostDirectory = Path.Combine(RepoRoot(), "tests", "timewarp-dev-tools-diagrams-test-host");
      string hostProject = Path.Combine(hostDirectory, "timewarp-dev-tools-diagrams-test-host.csproj");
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
        .WithEnvironmentVariable("Diagrams__RepositoryRoot", FixtureCopy)
        .WithNoValidation()
        .CaptureAsync(HostCancellationTokenSource.Token);

      await WaitForHostAsync();

      int install = Microsoft.Playwright.Program.Main(["install", "chromium"]);
      install.ShouldBe(0, "playwright install chromium failed");
      Playwright = await Microsoft.Playwright.Playwright.CreateAsync();
      Browser = await Playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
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

      try
      {
        Directory.Delete(FixtureCopy, recursive: true);
      }
      catch (IOException)
      {
      }
    }

    public static async Task LongList_Should_ScrollOnItsOwnWhileTheShellDoesNot()
    {
      Dictionary<string, string> scrollbarColors = [];
      foreach ((ColorScheme colorScheme, string name) in new[] { (ColorScheme.Dark, "dark"), (ColorScheme.Light, "light") })
      {
        IPage page = await OpenAsync(colorScheme);
        try
        {
          (await page.Locator("[data-qa=diagrams-item]").CountAsync()).ShouldBe(37);
          JsonElement metrics = await page.EvaluateAsync<JsonElement>("""
            () => {
              const list = document.querySelector('.diagram-list');
              const content = document.querySelector('.devtools-content');
              const scroller = document.scrollingElement;
              return {
                theme: document.body.dataset.theme || 'light',
                listScroll: list.scrollHeight, listClient: list.clientHeight,
                contentScroll: content.scrollHeight, contentClient: content.clientHeight,
                pageScroll: scroller.scrollHeight, pageClient: scroller.clientHeight,
                scrollbar: getComputedStyle(list).scrollbarColor
              };
            }
            """);
          metrics.GetProperty("theme").GetString().ShouldBe(name);
          metrics.GetProperty("listScroll").GetDouble().ShouldBeGreaterThan(metrics.GetProperty("listClient").GetDouble());
          metrics.GetProperty("contentScroll").GetDouble().ShouldBeLessThanOrEqualTo(metrics.GetProperty("contentClient").GetDouble());
          metrics.GetProperty("pageScroll").GetDouble().ShouldBeLessThanOrEqualTo(metrics.GetProperty("pageClient").GetDouble());
          scrollbarColors[name] = metrics.GetProperty("scrollbar").GetString() ?? "";
        }
        finally
        {
          await page.Context.CloseAsync();
        }
      }

      scrollbarColors["dark"].ShouldNotBe(scrollbarColors["light"]);
    }

    public static async Task LastItemClick_Should_KeepTheDiagramInTheViewport()
    {
      foreach ((ColorScheme colorScheme, string name) in new[] { (ColorScheme.Dark, "dark"), (ColorScheme.Light, "light") })
      {
        IPage page = await OpenAsync(colorScheme);
        try
        {
          ILocator lastItemLocator = page.Locator("[data-qa=diagrams-item]").Last;
          string lastName = await lastItemLocator.GetAttributeAsync("data-name") ?? "";
          lastName.ShouldBe("vehicle-registry");
          await lastItemLocator.ScrollIntoViewIfNeededAsync();
          await lastItemLocator.ClickAsync();
          await page.Locator("[data-qa=diagrams-selected-name]").Filter(new LocatorFilterOptions { HasText = lastName }).WaitForAsync();
          await page.Locator("[data-qa=diagram-viewport][data-diagram-id*='vehicle-registry'] [data-qa=viewport-stage] svg").WaitForAsync();

          JsonElement metrics = await page.EvaluateAsync<JsonElement>(GeometryScript);
          metrics.GetProperty("listScrollTop").GetDouble().ShouldBeGreaterThan(0);
          metrics.GetProperty("contentScrollTop").GetDouble().ShouldBe(0);
          metrics.GetProperty("pageScrollTop").GetDouble().ShouldBe(0);
          AssertInside(metrics.GetProperty("main"), "diagram-main");
          AssertInside(metrics.GetProperty("stage"), "viewport stage");
          AssertInside(metrics.GetProperty("item"), "last item");
          metrics.GetProperty("stage").GetProperty("height").GetDouble().ShouldBeGreaterThan(300);
          await SaveEvidenceAsync(page, $"diagrams-long-list-{name}.png");
        }
        finally
        {
          await page.Context.CloseAsync();
        }
      }
    }

    public static async Task ShowSource_Should_StackTheSourceUnderTheDiagramAtFullWidth()
    {
      foreach ((ColorScheme colorScheme, string name) in new[] { (ColorScheme.Dark, "dark"), (ColorScheme.Light, "light") })
      {
        IPage page = await OpenAsync(colorScheme);
        try
        {
          await page.Locator("[data-qa=diagrams-toggle-source]").ClickAsync();
          await page.Locator("[data-qa=diagrams-source-pane]").WaitForAsync();
          await WaitForDrawingInsideStageAsync(page, "after Show source");

          JsonElement metrics = await page.EvaluateAsync<JsonElement>(GeometryScript);
          JsonElement main = metrics.GetProperty("main");
          JsonElement viewport = metrics.GetProperty("viewport");
          JsonElement source = metrics.GetProperty("source");
          source.GetProperty("top").GetDouble().ShouldBeGreaterThanOrEqualTo(viewport.GetProperty("bottom").GetDouble() - 1);
          source.GetProperty("width").GetDouble().ShouldBe(main.GetProperty("width").GetDouble(), 2);
          viewport.GetProperty("width").GetDouble().ShouldBe(main.GetProperty("width").GetDouble(), 2);
          AssertInside(viewport, "viewport");
          AssertInside(source, "source pane");
          metrics.GetProperty("contentScrollTop").GetDouble().ShouldBe(0);
          metrics.GetProperty("sourceLinesOverflow").GetString().ShouldBe("auto");
          JsonElement sourceLines = metrics.GetProperty("sourceLines");
          sourceLines.GetProperty("right").GetDouble().ShouldBeLessThanOrEqualTo(source.GetProperty("right").GetDouble() + 1, "the source lines are wider than the source pane");
          sourceLines.GetProperty("scrollWidth").GetDouble().ShouldBeGreaterThan(sourceLines.GetProperty("clientWidth").GetDouble(), "the long fixture comment does not scroll sideways");
          double scrolled = await page.Locator("[data-qa=diagrams-source-lines]").EvaluateAsync<double>("list => { list.scrollLeft = list.scrollWidth; return list.scrollLeft; }");
          scrolled.ShouldBeGreaterThan(0, "the source lines cannot be scrolled sideways");
          await SaveEvidenceAsync(page, $"diagrams-show-source-{name}.png");

          double mainWidth = main.GetProperty("width").GetDouble();
          await page.Locator("[data-qa=diagrams-toggle-list]").ClickAsync();
          await page.Locator("[data-qa=diagrams-sidebar]").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
          JsonElement collapsed = await page.EvaluateAsync<JsonElement>(GeometryScript);
          collapsed.GetProperty("main").GetProperty("width").GetDouble().ShouldBeGreaterThan(mainWidth + 150);
          await WaitForDrawingInsideStageAsync(page, "after Hide list");
          collapsed.GetProperty("source").GetProperty("width").GetDouble().ShouldBe(collapsed.GetProperty("main").GetProperty("width").GetDouble(), 2);
          (await page.Locator("[data-qa=diagrams-toggle-list]").TextContentAsync() ?? "").Trim().ShouldBe("Show list");

          await page.Locator("[data-qa=diagrams-toggle-list]").ClickAsync();
          await page.Locator("[data-qa=diagrams-sidebar]").WaitForAsync();
        }
        finally
        {
          await page.Context.CloseAsync();
        }
      }
    }

    private const string GeometryScript = """
      () => {
        const box = selector => {
          const element = document.querySelector(selector);
          if (!element) { return null; }
          const rect = element.getBoundingClientRect();
          return { top: rect.top, bottom: rect.bottom, left: rect.left, right: rect.right, width: rect.width, height: rect.height };
        };
        const list = document.querySelector('.diagram-list');
        const sourceLines = document.querySelector('[data-qa=diagrams-source-lines]');
        return {
          windowWidth: window.innerWidth, windowHeight: window.innerHeight,
          listScrollTop: list ? list.scrollTop : 0,
          contentScrollTop: document.querySelector('.devtools-content').scrollTop,
          pageScrollTop: document.scrollingElement.scrollTop,
          main: box('[data-qa=diagrams-main]'),
          viewport: box('[data-qa=diagram-viewport]'),
          stage: box('[data-qa=viewport-stage]'),
          source: box('[data-qa=diagrams-source-pane]'),
          item: box('[data-qa=diagrams-item][aria-current=true]'),
          sourceLinesOverflow: sourceLines ? getComputedStyle(sourceLines).overflowY : '',
          sourceLines: sourceLines
            ? { right: sourceLines.getBoundingClientRect().right, scrollWidth: sourceLines.scrollWidth, clientWidth: sourceLines.clientWidth }
            : null
        };
      }
      """;

    private static async Task WaitForDrawingInsideStageAsync(IPage page, string when)
    {
      const string InsideScript = """
        () => {
          const stage = document.querySelector('[data-qa=viewport-stage]');
          const svg = stage?.querySelector('svg');
          if (!stage || !svg) { return false; }
          const s = stage.getBoundingClientRect();
          const d = svg.getBoundingClientRect();
          return d.left >= s.left - 1 && d.right <= s.right + 1 && d.top >= s.top - 1 && d.bottom <= s.bottom + 1;
        }
        """;
      bool inside = true;
      try
      {
        await page.WaitForFunctionAsync(InsideScript, null, new PageWaitForFunctionOptions { Timeout = 5_000 });
      }
      catch (System.TimeoutException)
      {
        inside = false;
      }

      string scale = await page.Locator("[data-qa=viewport-stage]").GetAttributeAsync("data-scale") ?? "";
      inside.ShouldBeTrue($"The drawing is not inside the stage {when} (scale {scale}).");
    }

    private static void AssertInside(JsonElement box, string what)
    {
      box.ValueKind.ShouldBe(JsonValueKind.Object, $"{what} is not on the page");
      box.GetProperty("top").GetDouble().ShouldBeGreaterThanOrEqualTo(0, $"{what} starts above the viewport");
      box.GetProperty("bottom").GetDouble().ShouldBeLessThanOrEqualTo(ViewportHeight, $"{what} ends below the viewport");
      box.GetProperty("left").GetDouble().ShouldBeGreaterThanOrEqualTo(0, $"{what} starts left of the viewport");
      box.GetProperty("right").GetDouble().ShouldBeLessThanOrEqualTo(ViewportWidth, $"{what} ends right of the viewport");
    }

    private static async Task SaveEvidenceAsync(IPage page, string fileName)
    {
      string? evidenceDirectory = Environment.GetEnvironmentVariable("DIAGRAMS_EVIDENCE_DIRECTORY");
      if (string.IsNullOrWhiteSpace(evidenceDirectory))
      {
        return;
      }

      Directory.CreateDirectory(evidenceDirectory);
      await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(evidenceDirectory, fileName) });
    }

    private static async Task<IPage> OpenAsync(ColorScheme colorScheme)
    {
      IBrowserContext browserContext = await Browser!.NewContextAsync
      (
        new BrowserNewContextOptions { ViewportSize = new ViewportSize { Width = ViewportWidth, Height = ViewportHeight }, ColorScheme = colorScheme }
      );
      IPage page = await browserContext.NewPageAsync();
      IResponse? response = await page.GotoAsync(new Uri(BaseUri!, "diagrams").ToString());
      response.ShouldNotBeNull();
      response.Status.ShouldBe(200);
      await page.Locator("[data-qa=diagrams][data-interactive=true]").WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
      await page.Locator("[data-qa=viewport-stage][data-scale]").WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
      return page;
    }

    private static async Task WaitForHostAsync()
    {
      using HttpClient httpClient = new() { BaseAddress = BaseUri, Timeout = TimeSpan.FromSeconds(5) };
      for (int attempt = 0; attempt < 120; attempt++)
      {
        if (HostRun!.IsCompleted)
        {
          CommandOutput commandOutput = await HostRun;
          throw new InvalidOperationException($"The Diagrams test host exited early ({commandOutput.ExitCode}):\n{commandOutput.Combined}");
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

      throw new TimeoutException($"The Diagrams test host did not answer on {BaseUri} within 60 seconds.");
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
