#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:package TimeWarp.Amuru
#:package TimeWarp.Amuru.Tools
#:package Microsoft.Playwright
#:project $(TestsDirectory)timewarp-dev-tools-test-support/timewarp-dev-tools-test-support.csproj
#:property PublishAot=false

#region Purpose
// Closed-box check of the Repo Explorer sidebar on a large repository in a real browser (task 023):
// an open project of over a thousand rows renders through <Virtualize>; "/", Escape, the arrow keys,
// Home and End move a visible focus through it, End reaching a row Virtualize had not drawn; a tree
// click does not move the sidebar; and a cold link to a deep type, slice or route shows its row
// without scrolling by hand, in both themes.
#endregion

#region Design
// SetupOnce writes a repository into a temp folder: one project, big-app, with 30 slices
// (Big.Features.Area00 to Area29), each 40 classes and one [ApiRoute] GET api/areaNN/items with its
// handler, over stand-ins for ApiRouteAttribute and IRequestHandler like the Repo Explorer fixture's,
// and the fixture's way of stopping the props search (no package, so the restore needs no network).
// It then builds the standalone host (Release), starts it on a free loopback port with
// RepoExplorer__RepositoryRoot set to that folder, and installs Chromium, as
// repo-explorer-deep-links.browser.cs does. Every test opens a new browser context, so each load is
// a new circuit with the tree collapsed.
// The viewport is 1280 x 720, so the sidebar holds about 25 rows and every deep row starts below its
// fold. Opening the slices goes bottom-up with ArrowRight on each slice row: the rows above an opened
// slice do not move, so the next slice row is still drawn. "Visible" means the row lies between the
// bottom of the sticky filter tools and the bottom of the sidebar. The sidebar's data-revealed
// (repo-explorer-tree.js) names the row it last scrolled to, so a test waits for it instead of
// sleeping. Focus visibility is the row's :focus-visible match and its computed outline.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace RepoExplorerLargeTree_
{
  using System.Net;
  using System.Net.Sockets;
  using System.Text;
  using System.Text.Json;
  using Microsoft.Playwright;
  using static TimeWarp.DevTools.TestSupport.BrowserWaits;
  using TimeWarp.Amuru;

  [TestTag("ClosedBox")]
  [Timeout(900_000)]
  public class Browser_Given_
  {
    private const int SliceCount = 30;
    private const int TypesPerSlice = 40;
    private const string ProjectKey = "project:source/big-app/big-app.csproj";
    private static string RepositoryRoot = "";
    private static CancellationTokenSource? HostCancellationTokenSource;
    private static Task<CommandOutput>? HostRun;
    private static Uri? BaseUri;
    private static IPlaywright? Playwright;
    private static IBrowser? Browser;

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Browser_Given_>();

    public static async Task SetupOnce()
    {
      RepositoryRoot = Path.Combine(Path.GetTempPath(), "repo-explorer-large-tree-" + Guid.NewGuid().ToString("N"));
      WriteLargeRepository(RepositoryRoot);
      CommandOutput restoreCommandOutput = await DotNet.Restore()
        .WithProject(Path.Combine(RepositoryRoot, "big-repository.slnx"))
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
        .WithEnvironmentVariable("RepoExplorer__RepositoryRoot", RepositoryRoot)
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

      try
      {
        Directory.Delete(RepositoryRoot, recursive: true);
      }
      catch (IOException)
      {
      }
    }

    public static async Task LargeTree_Should_VirtualizeAndMoveAVisibleFocusFromTheKeyboard()
    {
      foreach (ColorScheme colorScheme in new[] { ColorScheme.Dark, ColorScheme.Light })
      {
        IPage page = await OpenAsync("", colorScheme);
        try
        {
          await OpenEverySliceAsync(page);
          ILocator treeLocator = page.Locator("[data-qa=repo-explorer-tree]");
          (await treeLocator.GetAttributeAsync("data-virtualized")).ShouldBe("true");
          int rowCount = int.Parse(await treeLocator.GetAttributeAsync("data-rows") ?? "0", System.Globalization.CultureInfo.InvariantCulture);
          rowCount.ShouldBeGreaterThan(SliceCount * TypesPerSlice);
          (await page.Locator("[data-row-index]").CountAsync()).ShouldBeLessThan(150, "Virtualize drew most of the rows.");
          new Uri(page.Url).AbsolutePath.ShouldBe("/repo-explorer", "A keyboard fold moved the URL.");

          await page.EvaluateAsync("() => document.activeElement?.blur()");
          await page.Keyboard.PressAsync("/");
          (await ActiveAsync(page)).GetProperty("qa").GetString().ShouldBe("repo-explorer-filter");
          await page.Keyboard.TypeAsync("Type39");
          await page.Locator("[data-qa=repo-explorer-filter-clear]").WaitForAsync();
          await page.Keyboard.PressAsync("Escape");
          await page.Locator("[data-qa=repo-explorer-filter-clear]").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
          await WaitForAsync(page, "() => document.activeElement?.dataset.rowKey !== undefined");
          await WaitForRevealedAsync(page);
          JsonElement afterEscape = await ActiveAsync(page);
          afterEscape.GetProperty("tabStop").GetBoolean().ShouldBeTrue();
          afterEscape.GetProperty("focusVisible").GetBoolean().ShouldBeTrue();

          await page.EvaluateAsync
          (
            """
            () => {
              for (const key of ['End', 'ArrowDown', 'ArrowDown']) {
                document.activeElement.dispatchEvent(new KeyboardEvent('keydown', { key, bubbles: true }));
              }
            }
            """
          );
          await WaitForAsync(page, $"() => document.activeElement?.closest('[data-row-index]')?.dataset.rowIndex === '{rowCount - 1}'");
          await WaitForRevealedAsync(page);
          JsonElement atEnd = await ActiveAsync(page);
          atEnd.GetProperty("inView").GetBoolean().ShouldBeTrue("End left the last row out of view.");
          atEnd.GetProperty("focusVisible").GetBoolean().ShouldBeTrue();
          atEnd.GetProperty("outline").GetString().ShouldStartWith("solid 2px");

          await page.Keyboard.PressAsync("ArrowUp");
          await page.Keyboard.PressAsync("ArrowUp");
          await WaitForAsync(page, $"() => document.activeElement?.closest('[data-row-index]')?.dataset.rowIndex === '{rowCount - 3}'");
          await page.Keyboard.PressAsync("ArrowLeft");
          await WaitForAsync(page, "() => document.activeElement?.closest('[data-qa=repo-explorer-slice]') !== null");
          await WaitForRevealedAsync(page);
          JsonElement atSlice = await ActiveAsync(page);
          atSlice.GetProperty("rowKey").GetString().ShouldBe($"{ProjectKey}|slice:Product:Area{SliceCount - 1:00}");
          atSlice.GetProperty("inView").GetBoolean().ShouldBeTrue();

          await page.Keyboard.PressAsync("Home");
          await WaitForAsync(page, "() => document.activeElement?.closest('[data-row-index]')?.dataset.rowIndex === '1'");
          await WaitForRevealedAsync(page);
          (await ActiveAsync(page)).GetProperty("inView").GetBoolean().ShouldBeTrue();

          double scrollTop = await ScrollSidebarAsync(page, 15_000);
          string clickedKey = await page.EvaluateAsync<string>
          (
            @"() => {
              const nav = document.querySelector('[data-qa=repo-explorer-sidebar]');
              const rect = nav.getBoundingClientRect();
              return document.elementFromPoint(rect.left + 60, rect.top + nav.clientHeight / 2).closest('[data-row-key]').dataset.rowKey;
            }"
          );
          clickedKey.ShouldStartWith("type:");
          await page.Locator($"[data-row-key=\"{clickedKey}\"]").ClickAsync();
          await WaitForPathPrefixAsync(page, "/repo-explorer/types/");
          await page.Locator($"[data-qa=repo-explorer-node][aria-current=true][data-row-key=\"{clickedKey}\"]").WaitForAsync();
          await page.WaitForTimeoutAsync(500);
          (await page.EvaluateAsync<double>("() => document.querySelector('[data-qa=repo-explorer-sidebar]').scrollTop")).ShouldBe(scrollTop, 1, "A tree click moved the sidebar.");
        }
        finally
        {
          await page.Context.CloseAsync();
        }
      }
    }

    public static async Task ColdLinks_Should_ShowTheSelectedRowWithoutScrolling()
    {
      string lastArea = $"area{SliceCount - 1:00}";
      (string SubPath, string RowKey)[] links =
      [
        ($"types/big-features-{lastArea}-type{TypesPerSlice - 1:00}", $"type:type-big-features-{lastArea}-type{TypesPerSlice - 1:00}"),
        ($"projects/big-app/slices/{lastArea}", $"{ProjectKey}|slice:Product:Area{SliceCount - 1:00}"),
        ($"routes/get/api-{lastArea}-items", $"route:GET api/{lastArea}/items|"),
      ];
      foreach (ColorScheme colorScheme in new[] { ColorScheme.Light, ColorScheme.Dark })
      {
        foreach ((string subPath, string rowKey) in links)
        {
          IPage page = await OpenAsync(subPath, colorScheme);
          try
          {
            ILocator selectedLocator = page.Locator("[data-qa=repo-explorer-node][aria-current=true]");
            await selectedLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
            string selectedKey = await selectedLocator.GetAttributeAsync("data-row-key") ?? "";
            selectedKey.ShouldStartWith(rowKey);
            await WaitForAsync(page, $"() => document.querySelector('[data-qa=repo-explorer-sidebar]').dataset.revealed === {JsonSerializer.Serialize(selectedKey)}");
            JsonElement row = await RowAsync(page, selectedKey);
            row.GetProperty("inView").GetBoolean().ShouldBeTrue($"The cold link {subPath} left its row out of view.");
            row.GetProperty("scrollTop").GetDouble().ShouldBeGreaterThan(0, $"The cold link {subPath} needed no scroll, so it does not test one.");
          }
          finally
          {
            await page.Context.CloseAsync();
          }
        }
      }
    }

    private static async Task OpenEverySliceAsync(IPage page)
    {
      ILocator projectRowLocator = page.Locator($"[data-row-key=\"{ProjectKey}\"]");
      await projectRowLocator.PressAsync("ArrowRight");
      await page.Locator("[data-qa=repo-explorer-project][data-open=true]").WaitForAsync();
      for (int sliceIndex = SliceCount - 1; sliceIndex >= 0; sliceIndex--)
      {
        string sliceKey = $"{ProjectKey}|slice:Product:Area{sliceIndex:00}";
        await page.Locator($"[data-row-key=\"{sliceKey}\"]").PressAsync("ArrowRight");
        await page.Locator($"[data-qa=repo-explorer-slice][data-key=\"{sliceKey}\"][data-open=true]").WaitForAsync();
      }
    }

    private static Task<double> ScrollSidebarAsync(IPage page, double scrollTop) =>
      page.EvaluateAsync<double>
      (
        @"async top => {
          const nav = document.querySelector('[data-qa=repo-explorer-sidebar]');
          nav.scrollTop = top;
          await new Promise(resolve => setTimeout(resolve, 800));
          return nav.scrollTop;
        }",
        scrollTop
      );

    private static Task<JsonElement> ActiveAsync(IPage page) =>
      page.EvaluateAsync<JsonElement>
      (
        @"() => {
          const active = document.activeElement;
          const result = Row(active);
          result.qa = active.dataset.qa ?? null;
          result.tabStop = active.getAttribute('tabindex') === '0';
          result.focusVisible = active.matches(':focus-visible');
          const style = getComputedStyle(active);
          result.outline = style.outlineStyle + ' ' + style.outlineWidth;
          return result;
          function Row(element) {
            const nav = document.querySelector('[data-qa=repo-explorer-sidebar]');
            const tools = document.querySelector('[data-qa=repo-explorer-tree-tools]').getBoundingClientRect();
            const rect = element.getBoundingClientRect();
            const bottom = nav.getBoundingClientRect().top + nav.clientHeight;
            return { rowKey: element.dataset.rowKey ?? null, inView: rect.top >= tools.bottom - 1 && rect.bottom <= bottom + 1, scrollTop: nav.scrollTop };
          }
        }"
      );

    private static Task<JsonElement> RowAsync(IPage page, string rowKey) =>
      page.EvaluateAsync<JsonElement>
      (
        @"rowKey => {
          const nav = document.querySelector('[data-qa=repo-explorer-sidebar]');
          const element = nav.querySelector(`[data-row-key=""${CSS.escape(rowKey)}""]`);
          const tools = document.querySelector('[data-qa=repo-explorer-tree-tools]').getBoundingClientRect();
          const rect = element.getBoundingClientRect();
          const bottom = nav.getBoundingClientRect().top + nav.clientHeight;
          return { inView: rect.top >= tools.bottom - 1 && rect.bottom <= bottom + 1, scrollTop: nav.scrollTop };
        }",
        rowKey
      );

    private static Task WaitForRevealedAsync(IPage page) =>
      WaitForAsync(page, "() => document.querySelector('[data-qa=repo-explorer-sidebar]').dataset.revealed === document.activeElement?.dataset.rowKey");

    private static Task WaitForAsync(IPage page, string expression) =>
      page.WaitForFunctionAsync(expression, null, new PageWaitForFunctionOptions { Timeout = 30_000 });

    private static async Task<IPage> OpenAsync(string subPath, ColorScheme colorScheme)
    {
      IBrowserContext browserContext = await Browser!.NewContextAsync
      (
        new BrowserNewContextOptions { ViewportSize = new ViewportSize { Width = 1280, Height = 720 }, ColorScheme = colorScheme }
      );
      IPage page = await browserContext.NewPageAsync();
      IResponse? response = await page.GotoAsync(new Uri(BaseUri!, "repo-explorer" + (subPath.Length > 0 ? "/" + subPath : "")).ToString());
      response.ShouldNotBeNull();
      response.Status.ShouldBe(200);
      await page.Locator("[data-qa=repo-explorer][data-interactive=true]").WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
      await page.Locator($"[data-qa=repo-explorer-project][data-project=big-app]").WaitForAsync(new LocatorWaitForOptions { Timeout = 300_000 });
      (await page.EvaluateAsync<string?>("() => document.body.dataset.theme ?? 'light'")).ShouldBe(colorScheme == ColorScheme.Dark ? "dark" : "light");
      return page;
    }

    private static void WriteLargeRepository(string repositoryRoot)
    {
      string projectFolder = Path.Combine(repositoryRoot, "source", "big-app");
      Directory.CreateDirectory(projectFolder);
      File.WriteAllText(Path.Combine(repositoryRoot, "Directory.Build.props"), "<Project>\n  <PropertyGroup>\n    <TargetFramework>net11.0</TargetFramework>\n    <ImplicitUsings>enable</ImplicitUsings>\n    <Nullable>enable</Nullable>\n    <IsPackable>false</IsPackable>\n  </PropertyGroup>\n</Project>\n");
      File.WriteAllText(Path.Combine(repositoryRoot, "Directory.Packages.props"), "<Project>\n</Project>\n");
      File.WriteAllText(Path.Combine(repositoryRoot, "big-repository.slnx"), "<Solution>\n  <Project Path=\"source/big-app/big-app.csproj\" />\n</Solution>\n");
      File.WriteAllText(Path.Combine(projectFolder, "big-app.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n    <RootNamespace>Big</RootNamespace>\n  </PropertyGroup>\n</Project>\n");
      File.WriteAllText
      (
        Path.Combine(projectFolder, "foundation.cs"),
        "namespace Big.Foundation;\n\npublic enum HttpVerb\n{\n  Get,\n  Post,\n}\n\n"
        + "[AttributeUsage(AttributeTargets.Class)]\npublic sealed class ApiRouteAttribute(string template, HttpVerb httpVerb) : Attribute\n{\n  public string Template { get; } = template;\n\n  public HttpVerb HttpVerb { get; } = httpVerb;\n}\n\n"
        + "public interface IRequest<TResponse>;\n\npublic interface IRequestHandler<in TRequest, TResponse>\n  where TRequest : IRequest<TResponse>\n{\n  Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken);\n}\n"
      );
      for (int sliceIndex = 0; sliceIndex < SliceCount; sliceIndex++)
      {
        string area = $"Area{sliceIndex:00}";
        StringBuilder stringBuilder = new();
        stringBuilder.Append($"namespace Big.Features.{area};\n\nusing Big.Foundation;\n\n");
        for (int typeIndex = 0; typeIndex < TypesPerSlice; typeIndex++)
        {
          stringBuilder.Append($"public class Type{typeIndex:00};\n");
        }

        stringBuilder.Append($"\npublic static class GetItems\n{{\n  [ApiRoute(\"api/{area.ToLowerInvariant()}/items\", HttpVerb.Get)]\n  public sealed class Query : IRequest<int>;\n}}\n\n");
        stringBuilder.Append("public sealed class GetItemsHandler : IRequestHandler<GetItems.Query, int>\n{\n  public Task<int> Handle(GetItems.Query request, CancellationToken cancellationToken) => Task.FromResult(0);\n}\n");
        File.WriteAllText(Path.Combine(projectFolder, $"{area.ToLowerInvariant()}.cs"), stringBuilder.ToString());
      }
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
