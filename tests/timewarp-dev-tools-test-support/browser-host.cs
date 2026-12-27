#region Purpose
// Run a browser against a Release host with a restored fixture.
#endregion

#region Design
// Each suite owns a host and chooses the environment and lifetime of its fixture folder.
#endregion

namespace TimeWarp.DevTools.TestSupport;

public sealed class BrowserHost : IAsyncDisposable
{
  private readonly CancellationTokenSource HostCancellationTokenSource = new();
  private Task<CommandOutput>? HostRun;
  private IPlaywright? Playwright;
  public IBrowser Browser { get; private set; } = null!;
  public Uri BaseUri { get; private set; } = null!;

  public static string CopyFixture(string name)
  {
    string fixture = Path.Combine(TestRepository.RepoRoot(), "tests", "fixtures", "diagrams", name);
    string copy = Directory.CreateTempSubdirectory("diagrams-").FullName;
    foreach (string file in Directory.GetFiles(fixture, "*", SearchOption.AllDirectories).Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)))
    {
      string target = Path.Combine(copy, Path.GetRelativePath(fixture, file));
      Directory.CreateDirectory(Path.GetDirectoryName(target)!);
      File.Copy(file, target);
    }

    return copy;
  }

  public async Task StartAsync(string hostProject, string fixtureFolder, Dictionary<string, string> environment, bool showScrollbars = false)
  {
    CommandOutput restoreCommandOutput = await DotNet.Restore()
      .WithProject(Directory.GetFiles(fixtureFolder, "*.slnx").Single())
      .WithNoValidation()
      .CaptureAsync();
    restoreCommandOutput.Success.ShouldBeTrue(restoreCommandOutput.Combined);

    CommandOutput buildCommandOutput = await DotNet.Build()
      .WithProject(hostProject)
      .WithConfiguration("Release")
      .WithNoValidation()
      .CaptureAsync();
    buildCommandOutput.Success.ShouldBeTrue(buildCommandOutput.Combined);

    BaseUri = new($"http://127.0.0.1:{FreePort()}/");
    DotNetRunBuilder dotNetRunBuilder = DotNet.Run()
      .WithTarget(RunTarget.Project(hostProject))
      .WithConfiguration("Release")
      .WithNoBuild()
      .WithNoLaunchProfile()
      .WithArguments("--urls", BaseUri.ToString().TrimEnd('/'))
      .WithWorkingDirectory(Path.GetDirectoryName(hostProject)!)
      .WithEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");
    foreach ((string key, string value) in environment)
    {
      dotNetRunBuilder = dotNetRunBuilder.WithEnvironmentVariable(key, value);
    }

    HostRun = dotNetRunBuilder.WithNoValidation().CaptureAsync(HostCancellationTokenSource.Token);
    await WaitForHostAsync();
    Microsoft.Playwright.Program.Main(["install", "chromium"]).ShouldBe(0, "playwright install chromium failed");
    Playwright = await Microsoft.Playwright.Playwright.CreateAsync();
    Browser = await Playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
    {
      Headless = true,
      IgnoreDefaultArgs = showScrollbars ? ["--hide-scrollbars"] : null
    });
  }

  public async ValueTask DisposeAsync()
  {
    try
    {
      if (Browser is not null)
      {
        await Browser.DisposeAsync();
      }
    }
    finally
    {
      Playwright?.Dispose();
      using (HostCancellationTokenSource)
      {
        await HostCancellationTokenSource.CancelAsync();
        try
        {
          if (HostRun is not null)
          {
            await HostRun;
          }
        }
        catch (OperationCanceledException) when (HostCancellationTokenSource.IsCancellationRequested)
        {
        }
      }
    }
  }

  private async Task WaitForHostAsync()
  {
    using HttpClient httpClient = new() { BaseAddress = BaseUri, Timeout = TimeSpan.FromSeconds(5) };
    for (int attempt = 0; attempt < 120; attempt++)
    {
      if (HostRun!.IsCompleted)
      {
        CommandOutput commandOutput = await HostRun;
        throw new InvalidOperationException($"The test host exited early ({commandOutput.ExitCode}):\n{commandOutput.Combined}");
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

    throw new TimeoutException($"The test host did not answer on {BaseUri} within 60 seconds.");
  }

  private static int FreePort()
  {
    using TcpListener tcpListener = new(IPAddress.Loopback, 0);
    tcpListener.Start();
    return ((IPEndPoint)tcpListener.LocalEndpoint).Port;
  }
}
