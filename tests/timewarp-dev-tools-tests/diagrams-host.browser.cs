#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:package TimeWarp.Amuru
#:package TimeWarp.Amuru.Tools
#:package Microsoft.Playwright
#:property PublishAot=false

#region Purpose
// Closed-box check of the Diagrams page in a real browser against the Diagrams test host (the shell, the Repo Explorer and Diagrams with fake providers, tests/timewarp-dev-tools-diagrams-test-host; the product's standalone host does not add Diagrams): theme
// colours, pan and zoom, exports, click-to-copy, live reload that keeps the view, and the dimmed last
// good drawing under the diagnostics banner after an invalid edit.
#endregion

#region Design
// SetupOnce copies tests/fixtures/diagrams/sample-repository to a temporary folder (the tests edit
// its door-machine.cs), restores it (no package, so no network), builds the host (Release), and
// starts it on a free loopback port in Development with Diagrams__RepositoryRoot set to the copy and
// a short debounce. RepoExplorer__RepositoryRoot is empty so the Repo Explorer reads nothing.
// Chromium runs headless. Jaribu runs the tests in declaration order and the host keeps one catalog,
// so the edits come last and each edit test writes the text it needs. The viewport script exposes
// its view on the stage (data-scale, data-x, data-y) and every copy on a status element
// (data-copied), so the tests need no clipboard permission. The invalid-edit test zooms first: a
// manual view is kept when the error banner shrinks the stage, while an automatic fit would refit. The process runs under Amuru; cancelling
// its token stops it in CleanUpOnce.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace DiagramsHost_
{
  using System.Globalization;
  using System.Net;
  using System.Net.Sockets;
  using System.Text.Json;
  using Microsoft.Playwright;
  using TimeWarp.Amuru;

  [TestTag("ClosedBox")]
  [Timeout(600_000)]
  public class Browser_Given_
  {
    private const string MachineReference = "source/door-model/door-machine.cs";
    private static CancellationTokenSource? HostCancellationTokenSource;
    private static Task<CommandOutput>? HostRun;
    private static Uri? BaseUri;
    private static IPlaywright? Playwright;
    private static IBrowser? Browser;
    private static string FixtureCopy = "";
    private static string MachineText = "";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Browser_Given_>();

    public static async Task SetupOnce()
    {
      FixtureCopy = Path.Combine(Path.GetTempPath(), "diagrams-browser-" + Guid.NewGuid().ToString("N"));
      string fixture = Path.Combine(RepoRoot(), "tests", "fixtures", "diagrams", "sample-repository");
      foreach (string file in Directory.GetFiles(fixture, "*", SearchOption.AllDirectories).Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)))
      {
        string target = Path.Combine(FixtureCopy, Path.GetRelativePath(fixture, file));
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(file, target);
      }

      MachineText = await File.ReadAllTextAsync(MachineFile());
      CommandOutput restoreCommandOutput = await DotNet.Restore()
        .WithProject(Path.Combine(FixtureCopy, "sample-repository.slnx"))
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
        .WithEnvironmentVariable("Diagrams__DebounceMilliseconds", "100")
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

    public static async Task Page_Should_DrawTheMachineAndAttachTheViewport()
    {
      IPage page = await OpenAsync(ColorScheme.Light);
      try
      {
        (await page.Locator("[data-qa=diagrams-selected-name]").TextContentAsync()).ShouldBe("door");
        (await page.Locator("[data-qa=diagrams-kind]").AllTextContentsAsync()).ShouldBe(["Observed Package Diagram", "State Machines", "Class Models"]);
        await page.Locator("[data-qa=diagram-viewport] svg [data-id=Closed]").WaitForAsync();
        (await Scale(page)).ShouldBeGreaterThan(0);
      }
      finally
      {
        await page.Context.CloseAsync();
      }
    }

    public static async Task Themes_Should_ColourTheDiagramFromTheDevToolsTokens()
    {
      const string ThemeScript = """
        () => {
          const viewport = document.querySelector('[data-qa=diagram-viewport]');
          const style = getComputedStyle(viewport);
          return {
            theme: document.body.dataset.theme || 'light',
            peleBg: style.getPropertyValue('--pele-bg').trim(),
            peleFg: style.getPropertyValue('--pele-fg').trim(),
            surface: getComputedStyle(document.body).getPropertyValue('--devtools-surface').trim(),
            ink: getComputedStyle(document.body).getPropertyValue('--devtools-ink').trim(),
            svgColor: getComputedStyle(viewport.querySelector('svg')).color
          };
        }
        """;
      Dictionary<string, JsonElement> themes = [];
      foreach ((ColorScheme colorScheme, string name) in new[] { (ColorScheme.Dark, "dark"), (ColorScheme.Light, "light") })
      {
        IPage page = await OpenAsync(colorScheme);
        try
        {
          JsonElement metrics = await page.EvaluateAsync<JsonElement>(ThemeScript);
          metrics.GetProperty("theme").GetString().ShouldBe(name);
          metrics.GetProperty("peleBg").GetString().ShouldBe(metrics.GetProperty("surface").GetString());
          metrics.GetProperty("peleFg").GetString().ShouldBe(metrics.GetProperty("ink").GetString());
          themes[name] = metrics;
        }
        finally
        {
          await page.Context.CloseAsync();
        }
      }

      themes["dark"].GetProperty("peleBg").GetString().ShouldNotBe(themes["light"].GetProperty("peleBg").GetString());
      themes["dark"].GetProperty("svgColor").GetString().ShouldNotBe(themes["light"].GetProperty("svgColor").GetString());
    }

    public static async Task Controls_Should_ZoomPanFitAndReset()
    {
      IPage page = await OpenAsync(ColorScheme.Light);
      try
      {
        await page.Locator("[data-qa=viewport-reset]").ClickAsync();
        (await Scale(page)).ShouldBe(1);
        (await page.Locator("[data-qa=viewport-zoom]").TextContentAsync()).ShouldBe("100%");

        await page.Locator("[data-qa=viewport-zoom-in]").ClickAsync();
        (await Scale(page)).ShouldBe(1.25, 0.001);
        await page.Locator("[data-qa=viewport-zoom-out]").ClickAsync();
        (await Scale(page)).ShouldBe(1, 0.001);

        ILocator stageLocator = page.Locator("[data-qa=viewport-stage]");
        LocatorBoundingBoxResult stageLocatorBoundingBoxResult = (await stageLocator.BoundingBoxAsync()).ShouldNotBeNull();
        await page.Mouse.MoveAsync(stageLocatorBoundingBoxResult.X + 40, stageLocatorBoundingBoxResult.Y + 40);
        await page.Mouse.WheelAsync(0, -400);
        await page.WaitForTimeoutAsync(100);
        (await Scale(page)).ShouldBeGreaterThan(1.1);

        double x = await Attribute(page, "data-x");
        double y = await Attribute(page, "data-y");
        await page.Mouse.MoveAsync(stageLocatorBoundingBoxResult.X + 60, stageLocatorBoundingBoxResult.Y + 60);
        await page.Mouse.DownAsync();
        await page.Mouse.MoveAsync(stageLocatorBoundingBoxResult.X + 110, stageLocatorBoundingBoxResult.Y + 90, new MouseMoveOptions { Steps = 5 });
        await page.Mouse.UpAsync();
        (await Attribute(page, "data-x")).ShouldBe(x + 50, 0.5);
        (await Attribute(page, "data-y")).ShouldBe(y + 30, 0.5);

        await page.Locator("[data-qa=viewport-fit]").ClickAsync();
        double fitScale = await Scale(page);
        JsonElement fit = await page.EvaluateAsync<JsonElement>("""
          () => {
            const stage = document.querySelector('[data-qa=viewport-stage]').getBoundingClientRect();
            const svg = document.querySelector('[data-qa=viewport-stage] svg').getBoundingClientRect();
            return { inside: svg.left >= stage.left - 1 && svg.right <= stage.right + 1 && svg.top >= stage.top - 1 && svg.bottom <= stage.bottom + 1 };
          }
          """);
        fit.GetProperty("inside").GetBoolean().ShouldBeTrue($"Fit (scale {fitScale}) left the drawing outside the stage.");
      }
      finally
      {
        await page.Context.CloseAsync();
      }
    }

    public static async Task ElementClick_Should_CopyItsFileAndLine()
    {
      IPage page = await OpenAsync(ColorScheme.Light);
      try
      {
        await page.Locator("[data-qa=viewport-stage] [data-id=Opened]").First.ClickAsync();
        await WaitForCopyAsync(page, "[data-qa=viewport-status]", $"{MachineReference}:21 — Opened");

        await page.Locator("[data-qa=diagrams-reference]").ClickAsync();
        await WaitForCopyAsync(page, "[data-qa=diagrams-copy-status]", $"{MachineReference}:14 — door");
      }
      finally
      {
        await page.Context.CloseAsync();
      }
    }

    public static async Task Exports_Should_CopyMermaidAndDownloadSvgAndPng()
    {
      IPage page = await OpenAsync(ColorScheme.Dark);
      try
      {
        await page.Locator("[data-qa=viewport-copy-mermaid]").ClickAsync();
        string mermaid = await CopiedAsync(page, "[data-qa=viewport-status]");
        mermaid.ShouldContain("stateDiagram-v2");
        mermaid.ShouldContain("[*] --> Closed");

        await page.Locator("[data-qa=viewport-copy-svg]").ClickAsync();
        (await CopiedAsync(page, "[data-qa=viewport-status]")).ShouldStartWith("<svg");

        IDownload svgDownload = await page.RunAndWaitForDownloadAsync(() => page.Locator("[data-qa=viewport-download-svg]").ClickAsync());
        svgDownload.SuggestedFilename.ShouldBe("state-machine-door.svg");
        string svg = await File.ReadAllTextAsync((await svgDownload.PathAsync()).ShouldNotBeNull());
        svg.ShouldStartWith("<svg");
        svg.ShouldContain("--pele-bg:#1f1f23");

        IDownload pngDownload = await page.RunAndWaitForDownloadAsync(() => page.Locator("[data-qa=viewport-download-png]").ClickAsync());
        pngDownload.SuggestedFilename.ShouldBe("state-machine-door.png");
        byte[] png = await File.ReadAllBytesAsync((await pngDownload.PathAsync()).ShouldNotBeNull());
        png.Length.ShouldBeGreaterThan(1000);
        png[..4].ShouldBe(new byte[] { 0x89, 0x50, 0x4E, 0x47 });
      }
      finally
      {
        await page.Context.CloseAsync();
      }
    }

    public static async Task LiveEdit_Should_RedrawAndKeepThePanAndZoom()
    {
      IPage page = await OpenAsync(ColorScheme.Light);
      try
      {
        await page.Locator("[data-qa=diagrams-toggle-source]").ClickAsync();
        await page.Locator("[data-qa=diagrams-source-pane]").WaitForAsync();
        await page.Locator("[data-qa=viewport-zoom-in]").ClickAsync();
        await page.Locator("[data-qa=viewport-zoom-in]").ClickAsync();
        (double scale, double x, double y) = (await Scale(page), await Attribute(page, "data-x"), await Attribute(page, "data-y"));
        (await page.Locator("[data-qa=viewport-stage] svg").InnerHTMLAsync()).ShouldNotContain("Jiggle");

        await File.WriteAllTextAsync(MachineFile(), MachineText.Replace(".State(DoorState.Locked)", ".State(DoorState.Locked)\n        .On<JiggleDoor>().GoTo(DoorState.Opened).Done()", StringComparison.Ordinal));

        await page.Locator("[data-qa=viewport-stage] svg").Filter(new LocatorFilterOptions { HasText = "JiggleDoor" }).WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
        (await Scale(page)).ShouldBe(scale, 0.0001);
        (await Attribute(page, "data-x")).ShouldBe(x, 0.05);
        (await Attribute(page, "data-y")).ShouldBe(y, 0.05);
        (await page.Locator("[data-qa=diagram-viewport]").GetAttributeAsync("data-stale")).ShouldBe("false");
        (await page.Locator("[data-qa=diagrams-source-lines]").TextContentAsync() ?? "").ShouldContain("JiggleDoor");
        (await page.Locator("[data-qa=diagrams-error-banner]").CountAsync()).ShouldBe(0);
      }
      finally
      {
        await page.Context.CloseAsync();
      }
    }

    public static async Task InvalidEdit_Should_DimTheLastGoodDrawingUnderTheBanner()
    {
      IPage page = await OpenAsync(ColorScheme.Light);
      try
      {
        await page.Locator("[data-qa=viewport-zoom-in]").ClickAsync();
        string goodSvg = await page.Locator("[data-qa=viewport-stage] svg").InnerHTMLAsync();
        double scale = await Scale(page);

        await File.WriteAllTextAsync(MachineFile(), MachineText.Replace("GoTo(DoorState.Locked)", "GoTo(DoorState.Jammed)", StringComparison.Ordinal));

        await page.Locator("[data-qa=diagrams-error-banner]").WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
        (await page.Locator("[data-qa=diagram-viewport]").GetAttributeAsync("data-stale")).ShouldBe("true");
        (await page.Locator("[data-qa=viewport-stage] svg").InnerHTMLAsync()).ShouldBe(goodSvg);
        (await Scale(page)).ShouldBe(scale, 0.0001);
        double opacity = double.Parse(await page.Locator("[data-qa=viewport-stage]").EvaluateAsync<string>("element => getComputedStyle(element).opacity"), CultureInfo.InvariantCulture);
        opacity.ShouldBeLessThan(1);

        await page.Locator("[data-qa=diagrams-banner-diagnostic]").First.ClickAsync();
        string copied = await CopiedAsync(page, "[data-qa=diagrams-copy-status]");
        copied.ShouldStartWith($"{MachineReference}:18 — ");
        copied.ShouldContain("Jammed");

        await File.WriteAllTextAsync(MachineFile(), MachineText);
        await page.Locator("[data-qa=diagrams-error-banner]").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 30_000 });
        (await page.Locator("[data-qa=diagram-viewport]").GetAttributeAsync("data-stale")).ShouldBe("false");
      }
      finally
      {
        await page.Context.CloseAsync();
      }
    }

    private static async Task<IPage> OpenAsync(ColorScheme colorScheme)
    {
      IBrowserContext browserContext = await Browser!.NewContextAsync
      (
        new BrowserNewContextOptions { ViewportSize = new ViewportSize { Width = 1600, Height = 1000 }, ColorScheme = colorScheme, AcceptDownloads = true }
      );
      IPage page = await browserContext.NewPageAsync();
      IResponse? response = await page.GotoAsync(new Uri(BaseUri!, "diagrams").ToString());
      response.ShouldNotBeNull();
      response.Status.ShouldBe(200);
      await page.Locator("[data-qa=diagrams][data-interactive=true]").WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
      await page.Locator("[data-qa=viewport-stage][data-scale]").WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
      return page;
    }

    private static async Task<double> Scale(IPage page) => await Attribute(page, "data-scale");

    private static async Task<double> Attribute(IPage page, string name) =>
      double.Parse(await page.Locator("[data-qa=viewport-stage]").GetAttributeAsync(name) ?? "NaN", CultureInfo.InvariantCulture);

    private static async Task<string> CopiedAsync(IPage page, string statusSelector)
    {
      ILocator statusLocator = page.Locator($"{statusSelector}[data-copied]:not([data-copied=''])");
      await statusLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 10_000 });
      return await statusLocator.GetAttributeAsync("data-copied") ?? "";
    }

    private static async Task WaitForCopyAsync(IPage page, string statusSelector, string expected)
    {
      for (int attempt = 0; attempt < 50; attempt++)
      {
        if (await page.Locator(statusSelector).GetAttributeAsync("data-copied") == expected)
        {
          return;
        }

        await page.WaitForTimeoutAsync(100);
      }

      (await page.Locator(statusSelector).GetAttributeAsync("data-copied")).ShouldBe(expected);
    }

    private static string MachineFile() => Path.Combine(FixtureCopy, "source", "door-model", "door-machine.cs");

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
