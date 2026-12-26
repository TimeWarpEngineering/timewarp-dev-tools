#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:package Microsoft.Playwright
#:project $(TestsDirectory)timewarp-dev-tools-test-support/timewarp-dev-tools-test-support.csproj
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
  using TimeWarp.DevTools.TestSupport;
  using static TimeWarp.DevTools.TestSupport.TestRepository;
  using System.Net;
  using Microsoft.Playwright;
  using static TimeWarp.DevTools.TestSupport.BrowserWaits;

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
    private static BrowserHost BrowserHost = null!;
    private static string FixtureCopy = "";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Browser_Given_>();

    public static async Task SetupOnce()
    {
      FixtureCopy = BrowserHost.CopyFixture("sample-repository");
      BrowserHost = new BrowserHost();
      await BrowserHost.StartAsync
      (
        Path.Combine(RepoRoot(), "tests", "timewarp-dev-tools-diagrams-test-host", "timewarp-dev-tools-diagrams-test-host.csproj"),
        FixtureCopy,
        new Dictionary<string, string>
        {
          ["RepoExplorer__RepositoryRoot"] = FixtureCopy,
          ["Diagrams__RepositoryRoot"] = FixtureCopy,
          ["Diagrams__DebounceMilliseconds"] = "100"
        }
      );
    }

    public static async Task CleanUpOnce()
    {
      await BrowserHost.DisposeAsync();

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
          await WaitForPathAsync(page, "/diagrams/" + ClassModel + "/elements/lock");
          await WaitForSelectedAsync(page, "door-parts");
          await page.Locator("[data-qa=diagram-viewport][data-highlighted=Lock]").WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });
          await page.Locator("[data-qa=viewport-stage] [data-id=Lock][data-selected=true]").WaitForAsync();

          ILocator openLocator = page.Locator("[data-qa=diagrams-open-in-repo-explorer]");
          await openLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = LinkTimeout });
          await openLocator.ClickAsync();
          await WaitForPathAsync(page, "/repo-explorer/" + LockType);
          await WaitForTypePaneAsync(page);
          await DiagramsLinks(page).First.WaitForAsync(new LocatorWaitForOptions { Timeout = LinkTimeout });

          await GoBackToAsync(page, "/diagrams/" + ClassModel + "/elements/lock");
          await page.Locator("[data-qa=diagram-viewport][data-highlighted=Lock]").WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });

          await GoBackToAsync(page, "/repo-explorer/" + LockType);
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
          await WaitForPathAsync(page, "/diagrams/" + Machine);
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
      IBrowserContext browserContext = await BrowserHost.Browser.NewContextAsync
      (
        new BrowserNewContextOptions { ViewportSize = new ViewportSize { Width = ViewportWidth, Height = ViewportHeight }, ColorScheme = colorScheme }
      );
      IPage page = await browserContext.NewPageAsync();
      IResponse? response = await page.GotoAsync(new Uri(BrowserHost.BaseUri, "repo-explorer/" + subPath).ToString());
      response.ShouldNotBeNull();
      response.Status.ShouldBe(200);
      await page.Locator("[data-qa=repo-explorer][data-interactive=true]").WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });
      return page;
    }
  }
}
