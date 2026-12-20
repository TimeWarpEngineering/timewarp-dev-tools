#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:package TimeWarp.Amuru
#:package TimeWarp.Amuru.Tools
#:package Microsoft.Playwright
#:property PublishAot=false

#region Purpose
// Closed-box check of the Repo Explorer's Diagrams links in a real browser (task 029): a type a
// diagram draws shows a Diagrams link that opens the diagram with the element highlighted, whose
// Open in Repo Explorer returns to the type, and Back and Forward walk that history; a slice whose
// folder declares models lists them; an edit of the model updates the type's links in place (live
// reload, no refresh). Both themes.
#endregion

#region Design
// The harness is diagrams-deep-links.browser.cs's. SetupOnce copies
// tests/fixtures/diagrams/sample-repository to a temporary folder, restores it (no package, so no
// network), builds the Diagrams test host (Release), and starts it on a free loopback port with both
// Diagrams__RepositoryRoot and RepoExplorer__RepositoryRoot set to the copy, so the Diagrams catalog
// draws the repository the Repo Explorer maps and its links are offered. The Repo Explorer's map
// comes from a design-time build the page starts once it is interactive, so the link
// waits are long. The Diagrams catalog loads the first time the pane asks, so the first answer may
// come after the pane's time-out: the pane shows the note, and the link once the load finishes
// (LinksChanged). Chromium runs headless at 1280 x 800 with prefers-color-scheme emulated for the
// theme (the shell's Theme: System follows it). When RELATED_LINKS_EVIDENCE_DIRECTORY is set, the
// runs save the task's evidence there, named for the route (light) and route-dark; otherwise nothing
// is written. The live-reload test edits the copy's class model and restores it; the host's debounce
// is 100 ms. The process runs under Amuru; cancelling its token stops it in CleanUpOnce.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace RepoExplorerRelatedLinksBrowser_
{
  using System.Net;
  using System.Net.Sockets;
  using Microsoft.Playwright;
  using TimeWarp.Amuru;

  [TestTag("ClosedBox")]
  [Timeout(900_000)]
  public class Browser_Given_
  {
    private const int ViewportWidth = 1280;
    private const int ViewportHeight = 800;
    private const string ClassModel = "class-model/source-door-model-door-class-model-door-parts";
    private const string Machine = "state-machine/source-door-model-door-machine-door";
    private const string LockType = "types/door-parts-lock";
    private const string DoorModelSlice = "projects/door-model/slices/outside-slices";
    private const float LinkTimeout = 240_000;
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
      FixtureCopy = Path.Combine(Path.GetTempPath(), "repo-explorer-related-links-" + Guid.NewGuid().ToString("N"));
      string fixture = Path.Combine(RepoRoot(), "tests", "fixtures", "diagrams", "sample-repository");
      foreach (string file in Directory.GetFiles(fixture, "*", SearchOption.AllDirectories).Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)))
      {
        string target = Path.Combine(FixtureCopy, Path.GetRelativePath(fixture, file));
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(file, target);
      }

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
        .WithEnvironmentVariable("RepoExplorer__RepositoryRoot", FixtureCopy)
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

    public static async Task TypeDrawnByADiagram_Should_LinkToTheHighlightedElementAndBack()
    {
      foreach ((ColorScheme colorScheme, string suffix) in new[] { (ColorScheme.Light, ""), (ColorScheme.Dark, "-dark") })
      {
        IPage page = await OpenAsync(colorScheme, LockType);
        try
        {
          ILocator linkLocator = DiagramsLinks(page);
          await linkLocator.First.WaitForAsync(new LocatorWaitForOptions { Timeout = LinkTimeout });
          await page.Locator("[data-qa=repo-explorer-related-failure]").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = LinkTimeout });
          (await linkLocator.CountAsync()).ShouldBe(1);
          (await linkLocator.GetAttributeAsync("href")).ShouldBe("/diagrams/" + ClassModel + "/elements/lock");
          (await linkLocator.TextContentAsync()).ShouldBe("door-parts");
          (await page.Locator("[data-qa=repo-explorer-related][data-group=Diagrams] h3").TextContentAsync()).ShouldBe("Diagrams");
          await SaveEvidenceAsync(page, $"repo-explorer-{LockType.Replace('/', '-')}{suffix}.png");

          await linkLocator.ClickAsync();
          await page.WaitForURLAsync(new Uri(BaseUri!, "diagrams/" + ClassModel + "/elements/lock").ToString());
          await WaitForSelectedAsync(page, "door-parts");
          await page.Locator("[data-qa=diagram-viewport][data-highlighted=Lock]").WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });
          await page.Locator("[data-qa=viewport-stage] [data-id=Lock][data-selected=true]").WaitForAsync();

          ILocator openLocator = page.Locator("[data-qa=diagrams-open-in-repo-explorer]");
          await openLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = LinkTimeout });
          await openLocator.ClickAsync();
          await page.WaitForURLAsync(new Uri(BaseUri!, "repo-explorer/" + LockType).ToString());
          await WaitForTypePaneAsync(page);
          await DiagramsLinks(page).First.WaitForAsync(new LocatorWaitForOptions { Timeout = LinkTimeout });

          await page.GoBackAsync();
          await page.WaitForURLAsync(new Uri(BaseUri!, "diagrams/" + ClassModel + "/elements/lock").ToString());
          await page.Locator("[data-qa=diagram-viewport][data-highlighted=Lock]").WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });

          await page.GoBackAsync();
          await page.WaitForURLAsync(new Uri(BaseUri!, "repo-explorer/" + LockType).ToString());
          await WaitForTypePaneAsync(page);
          await DiagramsLinks(page).First.WaitForAsync(new LocatorWaitForOptions { Timeout = LinkTimeout });
          (await page.Locator("[data-qa=plugin-error]").CountAsync()).ShouldBe(0);
        }
        finally
        {
          await page.Context.CloseAsync();
        }
      }
    }

    public static async Task SliceWhoseFolderDeclaresModels_Should_ListThem()
    {
      foreach ((ColorScheme colorScheme, string suffix) in new[] { (ColorScheme.Light, ""), (ColorScheme.Dark, "-dark") })
      {
        IPage page = await OpenAsync(colorScheme, DoorModelSlice);
        try
        {
          await page.Locator("[data-qa=repo-explorer-pane][data-pane=slice]").WaitForAsync(new LocatorWaitForOptions { Timeout = LinkTimeout });
          ILocator linkLocator = DiagramsLinks(page);
          await linkLocator.Nth(1).WaitForAsync(new LocatorWaitForOptions { Timeout = LinkTimeout });
          await page.Locator("[data-qa=repo-explorer-related-failure]").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = LinkTimeout });
          (await linkLocator.AllTextContentsAsync()).ShouldBe(["door", "door-parts"]);
          (await linkLocator.Nth(0).GetAttributeAsync("href")).ShouldBe("/diagrams/" + Machine);
          (await linkLocator.Nth(1).GetAttributeAsync("href")).ShouldBe("/diagrams/" + ClassModel);
          await SaveEvidenceAsync(page, $"repo-explorer-{DoorModelSlice.Replace('/', '-')}{suffix}.png");

          await linkLocator.Nth(0).ClickAsync();
          await page.WaitForURLAsync(new Uri(BaseUri!, "diagrams/" + Machine).ToString());
          await WaitForSelectedAsync(page, "door");
        }
        finally
        {
          await page.Context.CloseAsync();
        }
      }
    }

    public static async Task LiveReloadOfTheModel_Should_UpdateTheTypesLinksWithoutARefresh()
    {
      IPage page = await OpenAsync(ColorScheme.Light, LockType);
      string classModelFile = Path.Combine(FixtureCopy, "source", "door-model", "door-class-model.cs");
      string text = await File.ReadAllTextAsync(classModelFile);
      try
      {
        await DiagramsLinks(page).First.WaitForAsync(new LocatorWaitForOptions { Timeout = LinkTimeout });
        await page.EvaluateAsync("() => { window.relatedLinksMarker = 'still-here'; }");

        await File.WriteAllTextAsync(classModelFile, text.Replace("\"Lock\"", "\"Latch\"", StringComparison.Ordinal));
        await page.Locator("[data-qa=repo-explorer-related][data-group=Diagrams]").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 60_000 });

        await File.WriteAllTextAsync(classModelFile, text);
        await DiagramsLinks(page).First.WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
        (await page.EvaluateAsync<string>("() => window.relatedLinksMarker")).ShouldBe("still-here");
      }
      finally
      {
        await File.WriteAllTextAsync(classModelFile, text);
        await page.Context.CloseAsync();
      }
    }

    private static ILocator DiagramsLinks(IPage page) =>
      page.Locator("[data-qa=repo-explorer-related][data-group=Diagrams] [data-qa=repo-explorer-related-link-anchor]");

    private static async Task WaitForTypePaneAsync(IPage page)
    {
      await page.Locator("[data-qa=repo-explorer-pane][data-pane=type]").WaitForAsync(new LocatorWaitForOptions { Timeout = LinkTimeout });
      (await page.Locator("[data-qa=repo-explorer-pane]").TextContentAsync() ?? "").ShouldContain("Door.Parts.Lock");
    }

    private static async Task WaitForSelectedAsync(IPage page, string name) =>
      await page.Locator("[data-qa=diagrams-selected-name]").Filter(new LocatorFilterOptions { HasText = name }).WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });

    private static async Task SaveEvidenceAsync(IPage page, string fileName)
    {
      string? evidenceDirectory = Environment.GetEnvironmentVariable("RELATED_LINKS_EVIDENCE_DIRECTORY");
      if (string.IsNullOrWhiteSpace(evidenceDirectory))
      {
        return;
      }

      Directory.CreateDirectory(evidenceDirectory);
      await page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(evidenceDirectory, fileName) });
    }

    private static async Task<IPage> OpenAsync(ColorScheme colorScheme, string subPath)
    {
      IBrowserContext browserContext = await Browser!.NewContextAsync
      (
        new BrowserNewContextOptions { ViewportSize = new ViewportSize { Width = ViewportWidth, Height = ViewportHeight }, ColorScheme = colorScheme }
      );
      IPage page = await browserContext.NewPageAsync();
      IResponse? response = await page.GotoAsync(new Uri(BaseUri!, "repo-explorer/" + subPath).ToString());
      response.ShouldNotBeNull();
      response.Status.ShouldBe(200);
      await page.Locator("[data-qa=repo-explorer][data-interactive=true]").WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });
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
