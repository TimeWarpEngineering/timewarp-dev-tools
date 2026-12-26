#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:package Microsoft.Playwright
#:project $(TestsDirectory)timewarp-dev-tools-test-support/timewarp-dev-tools-test-support.csproj
#:property PublishAot=false

#region Purpose
// Closed-box check of the Repo Explorer page in a real browser (task 019): the page is bounded to the
// shell (the shell content and the document do not scroll, the sidebar tree and the detail pane end
// inside the window and each scrolls on its own) at 1886 x 1030 and 1280 x 800 in both themes, the
// Change repository popover works at 1280, and a route in the tree reaches its handler's type
// through the route pane (task 021; the overview's handler link and its #type-… anchor are gone).
// Also checks text contrast for shell, Repo Explorer and State inspector tokens in both themes.
#endregion

#region Design
// The standalone host omits State, so the contrast test loads its actual palette beside the shell
// and Explorer styles. Canvas composites translucent row highlights over the inspector paper.
// SetupOnce restores the Repo Explorer fixture (no package, so no network), builds the standalone
// host (Release), and starts it with dotnet run --no-build on a free loopback port in Development
// with RepoExplorer__RepositoryRoot set to the fixture, then installs Chromium (a no-op when it is
// installed). Chromium runs without Playwright's --hide-scrollbars default, so a scroll bar takes
// width the way it does in a desktop browser. The chosen repository is held by the host for every
// page and Jaribu runs the tests in declared order: the route-to-handler test reads the fixture (it
// has routes; the tree opens collapsed, so the handler's row exists only after its link opens its
// project and slice); the popover test opens this repository from the popover at 1280 x 800; the
// layout test then loads the page at each size and theme without opening anything, which also shows
// the choice survives a reload.
// The layout test fails on the one-long-page layout of task 012: on this repository (several
// screens tall when every project is open) the shell content scrolls there and there is no sidebar.
// It unchecks Hide tests and types the filter "e", which opens nearly every project and slice, so the
// tree overflows the sidebar at both sizes; the mouse wheel over the sidebar then moves only the
// sidebar. The detail pane's own wheel check runs when its overview is taller than the pane. Geometry
// is read in one evaluate per check. FluentUI drops body[data-theme] in light mode; the tokens' light
// values are the default, so a missing attribute is the light theme. The process runs under Amuru;
// cancelling its token stops it in CleanUpOnce.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace RepoExplorerLayout_
{
  using TimeWarp.DevTools.TestSupport;
  using static TimeWarp.DevTools.TestSupport.TestRepository;
  using System.Text.Json;
  using Microsoft.Playwright;

  [TestTag("ClosedBox")]
  [Timeout(900_000)]
  public class Browser_Given_
  {
    private const int ViewportWidth = 1886;
    private const int ViewportHeight = 1030;
    private static BrowserHost BrowserHost = null!;

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Browser_Given_>();

    public static async Task SetupOnce()
    {
      BrowserHost = new BrowserHost();
      await BrowserHost.StartAsync
      (
        Path.Combine(RepoRoot(), "source", "timewarp-dev-tools-host", "timewarp-dev-tools-host.csproj"),
        Path.Combine(FixturesRoot(), "sample-repository"),
        new Dictionary<string, string>
        {
          ["RepoExplorer__RepositoryRoot"] = Path.Combine(FixturesRoot(), "sample-repository")
        },
        showScrollbars: true
      );
    }

    public static async Task CleanUpOnce()
    {
      await BrowserHost.DisposeAsync();
    }

    public static async Task RouteInTheTree_Should_ReachItsHandlerTypeThroughTheRoutePane()
    {
      IPage page = await OpenRepoExplorerAsync(ColorScheme.Light, ViewportWidth, ViewportHeight);
      try
      {
        await WaitForMapAsync(page, "sample-repository.slnx");
        const string HandlerKey = "type:type-sample-features-todos-application-gettodohandler";
        (await page.Locator("[data-qa=repo-explorer-routes]").CountAsync()).ShouldBe(0);
        (await page.Locator("[id^=type-]").CountAsync()).ShouldBe(0);

        await page.Locator("[data-qa=repo-explorer-area][data-area=todos] > [data-qa=repo-explorer-area-row]").ClickAsync();
        await page.Locator("[data-qa=repo-explorer-route][data-route=\"GET api/todos/{TodoId}\"] [data-qa=repo-explorer-node]").ClickAsync();
        await page.Locator("[data-qa=repo-explorer-route-pane]").WaitForAsync();
        await page.Locator("[data-qa=repo-explorer-chain-handler-link]").ClickAsync();

        ILocator typeRowLocator = page.Locator($"[data-qa=repo-explorer-node][data-node-key=\"{HandlerKey}\"]");
        await typeRowLocator.WaitForAsync();
        (await typeRowLocator.GetAttributeAsync("aria-current")).ShouldBe("true");
        (await page.Locator("[data-qa=repo-explorer-selection-name]").TextContentAsync()).ShouldBe("GetTodoHandler");
        (await page.Locator("[data-qa=repo-explorer-selection-location]").TextContentAsync() ?? "").ShouldStartWith("source/sample-application/todos-handlers.cs:");
        new Uri(page.Url).AbsolutePath.ShouldBe("/repo-explorer/types/sample-features-todos-application-gettodohandler");
        new Uri(page.Url).Fragment.ShouldBeEmpty();
        (await page.Locator("[id^=type-]").CountAsync()).ShouldBe(0);
      }
      finally
      {
        await page.Context.CloseAsync();
      }
    }

    public static async Task ChangeRepository_Should_OpenAsAPopoverAt1280()
    {
      string repositoryRoot = RepoRoot();
      IPage page = await OpenRepoExplorerAsync(ColorScheme.Dark, 1280, 800);
      try
      {
        await WaitForMapAsync(page, "sample-repository.slnx");
        (await page.Locator("[data-qa=repo-explorer-chooser]").CountAsync()).ShouldBe(0);

        await page.Locator("[data-qa=repo-explorer-change]").ClickAsync();
        ILocator panelLocator = page.Locator("[data-qa=repo-explorer-chooser-panel].popover");
        await panelLocator.WaitForAsync();
        (await page.Locator("[data-qa=repo-explorer-change]").GetAttributeAsync("aria-expanded")).ShouldBe("true");
        (await page.Locator("[data-qa=repo-explorer-path]").InputValueAsync()).ShouldBe(Path.Combine(FixturesRoot(), "sample-repository"));
        await page.Locator("[data-qa=repo-explorer-browse]").ClickAsync();
        await WaitForFolderAsync(page, Path.Combine(FixturesRoot(), "sample-repository"));
        AssertInsideWindow(await panelLocator.BoundingBoxAsync(), 1280, 800, "the popover with the folder list");
        (await page.Locator("[data-qa=repo-explorer-chooser-panel] [data-qa=repo-explorer-browser]").CountAsync()).ShouldBe(1);

        await page.Locator("[data-qa=repo-explorer-path]").PressAsync("Escape");
        await panelLocator.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
        (await page.Locator("[data-qa=repo-explorer-change]").GetAttributeAsync("aria-expanded")).ShouldBe("false");

        await page.Locator("[data-qa=repo-explorer-change]").ClickAsync();
        ILocator pathLocator = page.Locator("[data-qa=repo-explorer-path]");
        await pathLocator.FillAsync(repositoryRoot);
        await pathLocator.PressAsync("Enter");
        await WaitForMapAsync(page, "timewarp-dev-tools.slnx");
        (await page.Locator("[data-qa=repo-explorer-chooser-panel]").CountAsync()).ShouldBe(0);
        (await page.Locator("[data-qa=repo-explorer-root]").TextContentAsync()).ShouldBe(repositoryRoot);
      }
      finally
      {
        await page.Context.CloseAsync();
      }
    }

    public static async Task Page_Should_StayInsideTheWindowWithPanesScrollingOnTheirOwn()
    {
      string repositoryRoot = RepoRoot();
      foreach ((int width, int height) in new[] { (ViewportWidth, ViewportHeight), (1280, 800) })
      {
        foreach ((ColorScheme colorScheme, string theme) in new[] { (ColorScheme.Dark, "dark"), (ColorScheme.Light, "light") })
        {
          IPage page = await OpenRepoExplorerAsync(colorScheme, width, height);
          try
          {
            await WaitForMapAsync(page, "timewarp-dev-tools.slnx");
            (await page.Locator("[data-qa=repo-explorer-root]").TextContentAsync()).ShouldBe(repositoryRoot);
            await AssertBoundedAsync(page, theme, width, height);
          }
          finally
          {
            await page.Context.CloseAsync();
          }
        }
      }
    }

    private const string LayoutScript = """
      () => {
        const box = element => {
          if (!element) { return null; }
          const rect = element.getBoundingClientRect();
          return { top: rect.top, bottom: rect.bottom, left: rect.left, right: rect.right, height: rect.height };
        };
        const content = document.querySelector('.devtools-content');
        const host = document.querySelector('.plugin-host');
        const page = document.querySelector('[data-qa=repo-explorer]');
        const sidebar = document.querySelector('[data-qa=repo-explorer-sidebar]');
        const detail = document.querySelector('[data-qa=repo-explorer-detail]');
        return {
          theme: document.body.dataset.theme || 'light',
          colorScheme: getComputedStyle(content).colorScheme,
          innerWidth: window.innerWidth, innerHeight: window.innerHeight,
          documentScrollHeight: document.scrollingElement.scrollHeight,
          contentScrollHeight: content.scrollHeight, contentClientHeight: content.clientHeight, contentScrollTop: content.scrollTop,
          hostHeight: host.getBoundingClientRect().height, pageHeight: page.getBoundingClientRect().height,
          sidebar: box(sidebar), detail: box(detail),
          sidebarOverflow: sidebar ? getComputedStyle(sidebar).overflowY : '',
          detailOverflow: detail ? getComputedStyle(detail).overflowY : '',
          sidebarScrollHeight: sidebar ? sidebar.scrollHeight : 0, sidebarClientHeight: sidebar ? sidebar.clientHeight : 0,
          sidebarScrollTop: sidebar ? sidebar.scrollTop : 0,
          detailScrollHeight: detail ? detail.scrollHeight : 0, detailClientHeight: detail ? detail.clientHeight : 0,
          detailScrollTop: detail ? detail.scrollTop : 0
        };
      }
      """;

    private static async Task AssertBoundedAsync(IPage page, string theme, int width, int height)
    {
      string at = $"at {width} x {height} {theme}";
      JsonElement metrics = await page.EvaluateAsync<JsonElement>(LayoutScript);
      metrics.GetProperty("theme").GetString().ShouldBe(theme);
      metrics.GetProperty("colorScheme").GetString().ShouldBe(theme);
      metrics.GetProperty("contentScrollHeight").GetDouble()
        .ShouldBeLessThanOrEqualTo(metrics.GetProperty("contentClientHeight").GetDouble(), $"The shell content scrolls {at}: the page grew past it.");
      metrics.GetProperty("documentScrollHeight").GetDouble()
        .ShouldBeLessThanOrEqualTo(metrics.GetProperty("innerHeight").GetDouble(), $"The document is taller than the window {at}.");
      metrics.GetProperty("pageHeight").GetDouble().ShouldBe(metrics.GetProperty("hostHeight").GetDouble(), 1, $"The page does not take the plugin host's height {at}.");
      metrics.GetProperty("sidebar").ValueKind.ShouldBe(JsonValueKind.Object, $"No sidebar {at}.");
      metrics.GetProperty("detail").ValueKind.ShouldBe(JsonValueKind.Object, $"No detail pane {at}.");
      metrics.GetProperty("sidebarOverflow").GetString().ShouldBe("auto");
      metrics.GetProperty("detailOverflow").GetString().ShouldBe("auto");
      metrics.GetProperty("sidebar").GetProperty("bottom").GetDouble().ShouldBeLessThanOrEqualTo(height, $"The sidebar ends below the window {at}.");
      metrics.GetProperty("detail").GetProperty("bottom").GetDouble().ShouldBeLessThanOrEqualTo(height, $"The detail pane ends below the window {at}.");
      metrics.GetProperty("detail").GetProperty("right").GetDouble().ShouldBeLessThanOrEqualTo(width, $"The detail pane ends right of the window {at}.");

      await page.Locator("[data-qa=repo-explorer-hide-tests]").UncheckAsync();
      await page.Locator("[data-qa=repo-explorer-hidden-tests]").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
      await page.Locator("[data-qa=repo-explorer-filter]").FillAsync("e");
      await page.Locator("[data-qa=repo-explorer-type]").First.WaitForAsync();
      JsonElement opened = await page.EvaluateAsync<JsonElement>(LayoutScript);
      opened.GetProperty("sidebarScrollHeight").GetDouble()
        .ShouldBeGreaterThan(opened.GetProperty("sidebarClientHeight").GetDouble(), $"The opened tree does not overflow the sidebar {at}.");
      opened.GetProperty("contentScrollHeight").GetDouble()
        .ShouldBeLessThanOrEqualTo(opened.GetProperty("contentClientHeight").GetDouble(), $"Opening the tree grew the shell content {at}.");

      LocatorBoundingBoxResult sidebarLocatorBoundingBoxResult = (await page.Locator("[data-qa=repo-explorer-sidebar]").BoundingBoxAsync()).ShouldNotBeNull();
      await page.Mouse.MoveAsync(sidebarLocatorBoundingBoxResult.X + (sidebarLocatorBoundingBoxResult.Width / 2), sidebarLocatorBoundingBoxResult.Y + (sidebarLocatorBoundingBoxResult.Height / 2));
      await page.Mouse.WheelAsync(0, 1200);
      await page.WaitForFunctionAsync("() => document.querySelector('[data-qa=repo-explorer-sidebar]').scrollTop > 0");
      JsonElement scrolled = await page.EvaluateAsync<JsonElement>(LayoutScript);
      scrolled.GetProperty("contentScrollTop").GetDouble().ShouldBe(0, $"The wheel over the sidebar moved the shell content {at}.");
      scrolled.GetProperty("detailScrollTop").GetDouble().ShouldBe(0, $"The wheel over the sidebar moved the detail pane {at}.");

      if (scrolled.GetProperty("detailScrollHeight").GetDouble() > scrolled.GetProperty("detailClientHeight").GetDouble())
      {
        double sidebarScrollTop = scrolled.GetProperty("sidebarScrollTop").GetDouble();
        LocatorBoundingBoxResult detailLocatorBoundingBoxResult = (await page.Locator("[data-qa=repo-explorer-detail]").BoundingBoxAsync()).ShouldNotBeNull();
        await page.Mouse.MoveAsync(detailLocatorBoundingBoxResult.X + (detailLocatorBoundingBoxResult.Width / 2), detailLocatorBoundingBoxResult.Y + (detailLocatorBoundingBoxResult.Height / 2));
        await page.Mouse.WheelAsync(0, 600);
        await page.WaitForFunctionAsync("() => document.querySelector('[data-qa=repo-explorer-detail]').scrollTop > 0");
        JsonElement detailScrolled = await page.EvaluateAsync<JsonElement>(LayoutScript);
        detailScrolled.GetProperty("sidebarScrollTop").GetDouble().ShouldBe(sidebarScrollTop, $"The wheel over the detail pane moved the sidebar {at}.");
        detailScrolled.GetProperty("contentScrollTop").GetDouble().ShouldBe(0, $"The wheel over the detail pane moved the shell content {at}.");
      }

      LocatorBoundingBoxResult? headerLocatorBoundingBoxResult = await page.Locator(".devtools-header").BoundingBoxAsync();
      LocatorBoundingBoxResult? navLocatorBoundingBoxResult = await page.Locator("[data-qa=plugin-nav]").BoundingBoxAsync();
      headerLocatorBoundingBoxResult.ShouldNotBeNull();
      navLocatorBoundingBoxResult.ShouldNotBeNull();
      headerLocatorBoundingBoxResult.Y.ShouldBe(0);
      navLocatorBoundingBoxResult.Y.ShouldBe(headerLocatorBoundingBoxResult.Height);
    }

    private static void AssertInsideWindow(LocatorBoundingBoxResult? locatorBoundingBoxResult, int width, int height, string what)
    {
      locatorBoundingBoxResult.ShouldNotBeNull($"{what} is not on the page");
      locatorBoundingBoxResult.X.ShouldBeGreaterThanOrEqualTo(0, $"{what} starts left of the window");
      locatorBoundingBoxResult.Y.ShouldBeGreaterThanOrEqualTo(0, $"{what} starts above the window");
      (locatorBoundingBoxResult.X + locatorBoundingBoxResult.Width).ShouldBeLessThanOrEqualTo(width, $"{what} ends right of the window");
      (locatorBoundingBoxResult.Y + locatorBoundingBoxResult.Height).ShouldBeLessThanOrEqualTo(height, $"{what} ends below the window");
    }

    public static async Task ThemeTokens_Should_KeepTextContrastInBothThemes()
    {
      IPage page = await OpenRepoExplorerAsync(ColorScheme.Dark, ViewportWidth, ViewportHeight);
      try
      {
        await page.AddStyleTagAsync(new PageAddStyleTagOptions
        {
          Path = Path.Combine(RepoRoot(), "source", "timewarp-dev-tools-state", "wwwroot", "tokens.css")
        });
        string[] failures = await page.EvaluateAsync<string[]>
        (
          """
          () => {
            const failures = [];
            const canvas = document.createElement('canvas').getContext('2d', { willReadFrequently: true });
            const style = getComputedStyle(document.querySelector('.repo-explorer'));
            function luminance(...layers) {
              for (const token of layers) {
                const color = style.getPropertyValue('--' + token).trim();
                if (!CSS.supports('color', color)) throw Error('Invalid color for ' + token);
                canvas.fillStyle = color;
                canvas.fillRect(0, 0, 1, 1);
              }
              const [r, g, b] = Array.from(canvas.getImageData(0, 0, 1, 1).data, byte => {
                const c = byte / 255;
                return c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4;
              });
              return 0.2126 * r + 0.7152 * g + 0.0722 * b;
            }
            for (const theme of ['light', 'dark']) {
              // Fluent removes the attribute for Light, even on a dark OS.
              if (theme === 'light') document.body.removeAttribute('data-theme');
              else document.body.dataset.theme = theme;
              if (style.colorScheme !== theme) failures.push(theme + ' color-scheme');
              if ((luminance('twe-paper') > 0.5) !== (theme === 'light')) failures.push(theme + ' inspector paper');
              function check(text, ...background) {
                const a = luminance(text);
                const b = luminance(...background);
                const ratio = (Math.max(a, b) + 0.05) / (Math.min(a, b) + 0.05);
                if (ratio < 4.5) failures.push(theme + ' ' + text + ' on ' + background + ': ' + ratio);
              }
              for (const surface of ['surface', 'chrome', 'hover', 'selected']) {
                for (const verb of ['get', 'post', 'put', 'delete'])
                  check('repo-verb-' + verb, 'devtools-' + surface);
                for (const ink of ['ink', 'ink-muted']) check('devtools-' + ink, 'devtools-' + surface);
              }
              check('devtools-danger-border', 'devtools-surface');
              const rowInks = ['ink', 'muted', 'status-ok', 'status-error',
                               'json-key', 'json-string', 'json-number', 'json-bool'];
              for (const ink of [...rowInks, 'ink-soft', 'warning']) {
                for (const surface of ['paper', 'background', 'background-soft'])
                  check('twe-' + ink, 'twe-' + surface);
              }
              for (const surface of ['paper-2', 'selected', 'init'])
                for (const ink of rowInks) check('twe-' + ink, 'twe-paper', 'twe-' + surface);
              check('twe-header-ink', 'twe-header');
              for (const change of ['added', 'removed', 'changed'])
                check('twe-diff-' + change, 'twe-paper', 'twe-diff-' + change + '-bg');
              for (let i = 0; i < 8; i++) check('twe-store-ink', 'twe-store-hue-' + i);
            }
            return failures;
          }
          """
        );
        failures.ShouldBeEmpty();
      }
      finally
      {
        await page.Context.CloseAsync();
      }
    }

    private static async Task<IPage> OpenRepoExplorerAsync(ColorScheme colorScheme, int width, int height)
    {
      IBrowserContext browserContext = await BrowserHost.Browser.NewContextAsync
      (
        new BrowserNewContextOptions { ViewportSize = new ViewportSize { Width = width, Height = height }, ColorScheme = colorScheme }
      );
      IPage page = await browserContext.NewPageAsync();
      IResponse? response = await page.GotoAsync(new Uri(BrowserHost.BaseUri, "repo-explorer").ToString());
      response.ShouldNotBeNull();
      response.Status.ShouldBe(200);
      await page.Locator("[data-qa=repo-explorer][data-interactive=true]").WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
      return page;
    }

    private static Task WaitForFolderAsync(IPage page, string folderPath) =>
      page.Locator($"[data-qa=repo-explorer-browser][data-folder=\"{folderPath}\"]").WaitForAsync();

    private static Task WaitForMapAsync(IPage page, string solutionFileName) =>
      page.Locator("[data-qa=repo-explorer-source]")
        .Filter(new LocatorFilterOptions { HasText = solutionFileName })
        .WaitForAsync(new LocatorWaitForOptions { Timeout = 300_000 });

    private static string FixturesRoot() => Path.Combine(RepoRoot(), "tests", "fixtures", "repo-explorer");
  }
}
