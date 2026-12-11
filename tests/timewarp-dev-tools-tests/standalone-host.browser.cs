#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:package TimeWarp.Amuru
#:package TimeWarp.Amuru.Tools
#:package Microsoft.Playwright
#:property PublishAot=false

#region Purpose
// Closed-box check: the standalone host starts with no AppHost, serves GET /_devtools/plugins with
// the Repo Explorer then About, and the shell loads in a real browser and goes interactive.
#endregion

#region Design
// SetupOnce builds the host (Release), starts it with dotnet run --no-build on a free loopback port
// in Development (so the static web assets manifest serves _framework and _content), waits for the
// plugins endpoint, and installs Chromium for Playwright (a no-op when it is already installed).
// The host gets an empty RepoExplorer__RepositoryRoot, so the run matches `dotnet run --project`
// with no configured path: `/` opens the Repo Explorer and shows its missing-path message, not the
// shell's error panel, and About still renders at /about.
// The process runs under Amuru; cancelling its token stops it in CleanUpOnce, and
// OperationCanceledException from that wait is the stop. A connection failure or a timeout while
// polling the plugins endpoint means the host is not listening yet. The browser check waits for
// the theme switch label to change after a click. The first click can land with the circuit still
// down, so the click is repeated while the label stays the same. That wait needs the server
// circuit, so it proves the page went interactive and not only that HTML arrived.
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
  [Timeout(300_000)]
  public class Browser_Given_
  {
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

    public static async Task RootPage_Should_ShowTheMissingPathMessage()
    {
      using HttpClient httpClient = new() { BaseAddress = BaseUri };

      string html = await httpClient.GetStringAsync(new Uri("/", UriKind.Relative));

      html.ShouldContain("aria-current=\"page\" data-plugin-id=\"repo-explorer\"");
      html.ShouldContain("data-qa=\"repo-explorer-message\"");
      html.ShouldContain("No repository is configured.");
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
