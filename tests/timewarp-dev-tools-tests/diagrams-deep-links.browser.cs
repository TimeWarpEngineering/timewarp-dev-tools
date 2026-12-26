#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:package TimeWarp.Amuru
#:package TimeWarp.Amuru.Tools
#:package Microsoft.Playwright
#:project $(TestsDirectory)timewarp-dev-tools-test-support/timewarp-dev-tools-test-support.csproj
#:property PublishAot=false

#region Purpose
// Closed-box check of the Diagrams deep links in a real browser (task 028): a cold link to a drawn
// element selects its diagram, highlights the element inside the stage and offers Open in Repo
// Explorer; a sidebar click puts the diagram in the address bar and Back and Forward restore the
// selection; a click on a drawn element replaces the URL with the element's; following its link
// opens the type's Repo Explorer pane and Back returns to the element; an unknown link shows the
// not-found note and the sidebar still works, also after Back to it with the list hidden. Both themes.
#endregion

#region Design
// After the rename, adding a second machine named door gives it the id that gate kept through
// the rename. Wait for door to reappear before checking that the open link still selects gate.
// SetupOnce copies tests/fixtures/diagrams/sample-repository to a temporary folder, restores it (no
// package, so no network), builds the Diagrams test host (Release), and starts it on a free loopback
// port with both Diagrams__RepositoryRoot and RepoExplorer__RepositoryRoot set to the copy, so the
// Repo Explorer maps the repository the Diagrams page draws and its links are offered. The Repo
// Explorer's map comes from a design-time build the page starts once it is interactive, so the link
// waits are long. Chromium runs headless at 1280 x 800 with prefers-color-scheme emulated for the
// theme (the shell's Theme: System follows it). When DIAGRAMS_EVIDENCE_DIRECTORY is set, the runs
// save the task's evidence there, named for the route (light) and route-dark; otherwise nothing is
// written. The process runs under Amuru; cancelling its token stops it in CleanUpOnce.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace DiagramsDeepLinksBrowser_
{
  using System.Net;
  using System.Net.Sockets;
  using System.Text.Json;
  using Microsoft.Playwright;
  using static TimeWarp.DevTools.TestSupport.BrowserWaits;
  using TimeWarp.Amuru;

  [TestTag("ClosedBox")]
  [Timeout(900_000)]
  public class Browser_Given_
  {
    private const int ViewportWidth = 1280;
    private const int ViewportHeight = 800;
    private const string ClassModel = "class-model/source-door-model-door-class-model-door-parts";
    private const string Machine = "state-machine/source-door-model-door-machine-door";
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
      FixtureCopy = Path.Combine(Path.GetTempPath(), "diagrams-deep-links-" + Guid.NewGuid().ToString("N"));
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

    public static async Task ParticipantSelection_Should_MarkBothBoxesBeforeLooseMatches()
    {
      IPage page = await OpenAsync(ColorScheme.Light, ClassModel + "/elements/lock");
      try
      {
        await page.Locator("[data-qa=diagram-viewport][data-highlighted=Lock]").WaitForAsync();
        await page.Locator("[data-qa=viewport-stage] svg").EvaluateAsync("""
          svg => {
            svg.innerHTML = `
              <g data-id="label"><text>Request Lock</text></g>
              <line data-id="lifeline:Lock" y2="100"/>
              <g class="pele-node" data-id="Lock"><rect width="80" height="20"/></g>
              <g class="pele-node" data-id="Lock"><rect y="100" width="80" height="20"/></g>`;
          }
          """);

        ILocator selectedLocator = page.Locator("[data-qa=viewport-stage] [data-selected=true]");
        (await selectedLocator.CountAsync()).ShouldBe(2);
        (await page.Locator(".pele-node[data-id=Lock][data-selected=true]").CountAsync()).ShouldBe(2);
      }
      finally
      {
        await page.Context.CloseAsync();
      }
    }

    public static async Task ColdElementLink_Should_HighlightTheElementAndLinkItsType()
    {
      foreach ((ColorScheme colorScheme, string suffix) in new[] { (ColorScheme.Light, ""), (ColorScheme.Dark, "-dark") })
      {
        IPage page = await OpenAsync(colorScheme, ClassModel + "/elements/lock");
        try
        {
          await WaitForSelectedAsync(page, "door-parts");
          await page.Locator("[data-qa=diagram-viewport][data-highlighted=Lock]").WaitForAsync();
          await page.Locator("[data-qa=viewport-stage] [data-id=Lock][data-selected=true]").WaitForAsync();
          JsonElement geometry = await page.EvaluateAsync<JsonElement>("""
            () => {
              const box = element => { const rect = element.getBoundingClientRect(); return { top: rect.top, bottom: rect.bottom, left: rect.left, right: rect.right }; };
              return {
                stage: box(document.querySelector('[data-qa=viewport-stage]')),
                element: box(document.querySelector('[data-qa=viewport-stage] [data-id=Lock]')),
                selectedCount: document.querySelectorAll('[data-qa=viewport-stage] [data-selected=true]').length
              };
            }
            """);
          geometry.GetProperty("selectedCount").GetInt32().ShouldBe(1);
          AssertInside(geometry.GetProperty("element"), geometry.GetProperty("stage"), "the highlighted element");

          ILocator openLocator = page.Locator("[data-qa=diagrams-open-in-repo-explorer]");
          await openLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = LinkTimeout });
          (await openLocator.GetAttributeAsync("href")).ShouldBe("/repo-explorer/types/door-parts-lock");
          (await page.Locator("[data-qa=diagrams-element-name]").TextContentAsync()).ShouldBe("Lock");

          await page.Locator("[data-qa=diagrams-toggle-source]").ClickAsync();
          ILocator sourcePathLocator = page.Locator("a[data-qa=diagrams-source-path]");
          await sourcePathLocator.WaitForAsync();
          (await sourcePathLocator.GetAttributeAsync("href")).ShouldBe("/repo-explorer/types/door-doorclassmodel");
          await SaveEvidenceAsync(page, $"diagrams-{ClassModel.Replace('/', '-')}-elements-lock{suffix}.png");
        }
        finally
        {
          await page.Context.CloseAsync();
        }
      }
    }

    public static async Task SidebarClick_Should_PutTheDiagramInTheUrlAndBackAndForwardRestoreIt()
    {
      IPage page = await OpenAsync(ColorScheme.Light, ClassModel);
      try
      {
        await WaitForSelectedAsync(page, "door-parts");

        await page.Locator("[data-qa=diagrams-item][data-name=door]").ClickAsync();
        await WaitForPathAsync(page, "/diagrams/" + Machine);
        await WaitForSelectedAsync(page, "door");

        await GoBackToAsync(page, "/diagrams/" + ClassModel);
        await WaitForSelectedAsync(page, "door-parts");
        (await page.Locator("[data-qa=diagrams-item][aria-current=true]").GetAttributeAsync("data-name")).ShouldBe("door-parts");

        await GoForwardToAsync(page, "/diagrams/" + Machine);
        await WaitForSelectedAsync(page, "door");
      }
      finally
      {
        await page.Context.CloseAsync();
      }
    }

    public static async Task ModelRename_Should_KeepTheElementAndReplaceTheHistoryEntry()
    {
      string file = Path.Combine(FixtureCopy, "source", "door-model", "door-machine.cs");
      string original = await File.ReadAllTextAsync(file);
      IPage page = await OpenAsync(ColorScheme.Light, ClassModel);
      try
      {
        await page.Locator("[data-qa=diagrams-item][data-name=door]").ClickAsync();
        await WaitForPathAsync(page, "/diagrams/" + Machine);
        await page.Locator("[data-qa=viewport-stage] [data-id=Closed]").ClickAsync();
        await WaitForPathAsync(page, "/diagrams/" + Machine + "/elements/closed");

        string renamed = original.Replace("\"door\"", "\"gate\"", StringComparison.Ordinal);
        await File.WriteAllTextAsync(file, renamed);
        await WaitForPathAsync(page, "/diagrams/state-machine/source-door-model-door-machine-gate/elements/closed");
        await WaitForSelectedAsync(page, "gate");
        await page.Locator("[data-qa=diagram-viewport][data-highlighted=Closed]").WaitForAsync();
        (await page.Locator("[data-qa=diagrams-not-found]").CountAsync()).ShouldBe(0);

        string gateUrl = page.Url;
        await File.WriteAllTextAsync(file, renamed + """

          public static class AnotherDoorMachine
          {
            public static object Definition() =>
              Machine.Named<DoorState, DoorLog>("door")
                .Initial(DoorState.Closed)
                .State(DoorState.Closed).Done()
                .Build();
          }
          """);
        await page.Locator("[data-qa=diagrams-item][data-name=door]").WaitForAsync();
        await WaitForSelectedAsync(page, "gate");
        page.Url.ShouldBe(gateUrl);
        await page.Locator("[data-qa=diagram-viewport][data-highlighted=Closed]").WaitForAsync();

        await GoBackToAsync(page, "/diagrams/" + ClassModel);
        await WaitForSelectedAsync(page, "door-parts");
      }
      finally
      {
        await File.WriteAllTextAsync(file, original);
        await page.Context.CloseAsync();
      }
    }

    public static async Task ElementClick_Should_PutTheElementInTheUrlAndItsLinkOpensTheRepoExplorer()
    {
      IPage page = await OpenAsync(ColorScheme.Light, ClassModel);
      try
      {
        await WaitForSelectedAsync(page, "door-parts");

        await page.Locator("[data-qa=viewport-stage] [data-id=Lock]").ClickAsync();
        await WaitForPathAsync(page, "/diagrams/" + ClassModel + "/elements/lock");
        (await page.Locator("[data-qa=viewport-status]").GetAttributeAsync("data-copied")).ShouldBe("source/door-model/door-class-model.cs:21 — Lock");
        await page.Locator("[data-qa=diagram-viewport][data-highlighted=Lock]").WaitForAsync();

        ILocator openLocator = page.Locator("[data-qa=diagrams-open-in-repo-explorer]");
        await openLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = LinkTimeout });
        await openLocator.ClickAsync();
        await WaitForPathAsync(page, "/repo-explorer/types/door-parts-lock");
        await page.Locator("[data-qa=repo-explorer-pane][data-pane=type]").WaitForAsync(new LocatorWaitForOptions { Timeout = LinkTimeout });
        (await page.Locator("[data-qa=repo-explorer-pane]").TextContentAsync() ?? "").ShouldContain("Door.Parts.Lock");

        await GoBackToAsync(page, "/diagrams/" + ClassModel + "/elements/lock");
        await WaitForSelectedAsync(page, "door-parts");
        await page.Locator("[data-qa=diagrams-element][data-element=Lock]").WaitForAsync();
        await page.Locator("[data-qa=diagram-viewport][data-highlighted=Lock]").WaitForAsync();
      }
      finally
      {
        await page.Context.CloseAsync();
      }
    }

    public static async Task UnknownLink_Should_ShowTheNotFoundNoteAndTheSidebarStillWorks()
    {
      foreach ((ColorScheme colorScheme, string suffix) in new[] { (ColorScheme.Light, ""), (ColorScheme.Dark, "-dark") })
      {
        IPage page = await OpenAsync(colorScheme, "class-model/no-such-model", waitForDrawing: false);
        try
        {
          ILocator noteLocator = page.Locator("[data-qa=diagrams-not-found]");
          await noteLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
          (await noteLocator.TextContentAsync()).ShouldBe("The diagram “class-model/no-such-model” was not found in this repository.");
          (await page.Locator("[data-qa=diagram-viewport]").CountAsync()).ShouldBe(0);
          (await page.Locator("[data-qa=plugin-error]").CountAsync()).ShouldBe(0);
          await SaveEvidenceAsync(page, $"diagrams-class-model-no-such-model{suffix}.png");

          await page.Locator("[data-qa=diagrams-item][data-name=door-parts]").ClickAsync();
          await WaitForPathAsync(page, "/diagrams/" + ClassModel);
          await WaitForSelectedAsync(page, "door-parts");
          (await noteLocator.CountAsync()).ShouldBe(0);
        }
        finally
        {
          await page.Context.CloseAsync();
        }
      }
    }

    public static async Task BackToUnknownLinkWithTheListHidden_Should_KeepShowList()
    {
      IPage page = await OpenAsync(ColorScheme.Light, "class-model/no-such-model", waitForDrawing: false);
      try
      {
        ILocator noteLocator = page.Locator("[data-qa=diagrams-not-found]");
        await noteLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });

        await page.Locator("[data-qa=diagrams-item][data-name=door-parts]").ClickAsync();
        await WaitForPathAsync(page, "/diagrams/" + ClassModel);
        await WaitForSelectedAsync(page, "door-parts");
        await page.Locator("[data-qa=diagrams-toggle-list]").ClickAsync();
        await page.Locator("[data-qa=diagrams-sidebar]").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });

        await GoBackToAsync(page, "/diagrams/class-model/no-such-model");
        await noteLocator.WaitForAsync();
        (await page.Locator("[data-qa=diagrams-selected-name]").CountAsync()).ShouldBe(0);

        ILocator toggleLocator = page.Locator("[data-qa=diagrams-toggle-list]");
        (await toggleLocator.TextContentAsync() ?? "").Trim().ShouldBe("Show list");
        await SaveEvidenceAsync(page, "diagrams-class-model-no-such-model-list-hidden.png");
        await toggleLocator.ClickAsync();
        await page.Locator("[data-qa=diagrams-sidebar]").WaitForAsync();
        await page.Locator("[data-qa=diagrams-item][data-name=door]").ClickAsync();
        await WaitForPathAsync(page, "/diagrams/" + Machine);
        await WaitForSelectedAsync(page, "door");
      }
      finally
      {
        await page.Context.CloseAsync();
      }
    }

    private static void AssertInside(JsonElement inner, JsonElement outer, string what)
    {
      inner.GetProperty("top").GetDouble().ShouldBeGreaterThanOrEqualTo(outer.GetProperty("top").GetDouble() - 1, $"{what} starts above the stage");
      inner.GetProperty("bottom").GetDouble().ShouldBeLessThanOrEqualTo(outer.GetProperty("bottom").GetDouble() + 1, $"{what} ends below the stage");
      inner.GetProperty("left").GetDouble().ShouldBeGreaterThanOrEqualTo(outer.GetProperty("left").GetDouble() - 1, $"{what} starts left of the stage");
      inner.GetProperty("right").GetDouble().ShouldBeLessThanOrEqualTo(outer.GetProperty("right").GetDouble() + 1, $"{what} ends right of the stage");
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

    private static async Task<IPage> OpenAsync(ColorScheme colorScheme, string subPath, bool waitForDrawing = true)
    {
      IBrowserContext browserContext = await Browser!.NewContextAsync
      (
        new BrowserNewContextOptions { ViewportSize = new ViewportSize { Width = ViewportWidth, Height = ViewportHeight }, ColorScheme = colorScheme }
      );
      IPage page = await browserContext.NewPageAsync();
      IResponse? response = await page.GotoAsync(new Uri(BaseUri!, "diagrams/" + subPath).ToString());
      response.ShouldNotBeNull();
      response.Status.ShouldBe(200);
      await page.Locator("[data-qa=diagrams][data-interactive=true]").WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });
      if (waitForDrawing)
      {
        await page.Locator("[data-qa=viewport-stage][data-scale]").WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });
      }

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
