#region Purpose
// Loads the configured repository once and keeps its map in memory for the page.
#endregion

#region Design
// One load per process until the page asks for Reload: every circuit and the prerender share the
// same Task. The map lives in memory only; nothing is written to disk. A missing setting, a path
// that does not exist, and a loader message each become a RepositoryExplorerResult message, and so
// does a load that throws, so the page renders a message and never the shell's error panel.
// The load runs on the thread pool so a design-time build never blocks the circuit's renderer.
// LoadTime covers the loader and the map builder.
#endregion

namespace TimeWarp.DevTools.RepoExplorer;

public sealed class RepositoryExplorer
{
  private readonly Lock GateLock = new();
  private readonly IOptions<RepoExplorerOptions> RepoExplorerOptions;
  private readonly IRepositoryLoader RepositoryLoader;
  private readonly ILogger<RepositoryExplorer> Logger;
  private Task<RepositoryExplorerResult>? Current;

  public RepositoryExplorer(IOptions<RepoExplorerOptions> repoExplorerOptions, IRepositoryLoader repositoryLoader, ILogger<RepositoryExplorer> logger)
  {
    RepoExplorerOptions = repoExplorerOptions ?? throw new ArgumentNullException(nameof(repoExplorerOptions));
    RepositoryLoader = repositoryLoader ?? throw new ArgumentNullException(nameof(repositoryLoader));
    Logger = logger ?? throw new ArgumentNullException(nameof(logger));
  }

  public Task<RepositoryExplorerResult> GetAsync()
  {
    lock (GateLock)
    {
      return Current ??= Task.Run(LoadAsync);
    }
  }

  public Task<RepositoryExplorerResult> ReloadAsync()
  {
    lock (GateLock)
    {
      return Current = Task.Run(LoadAsync);
    }
  }

  private async Task<RepositoryExplorerResult> LoadAsync()
  {
    string? configured = RepoExplorerOptions.Value.RepositoryRoot;
    if (string.IsNullOrWhiteSpace(configured))
    {
      return RepositoryExplorerResult.FromMessage
      (
        null,
        $"No repository is configured. Pass a repository root to AddRepoExplorer, or set {TimeWarp.DevTools.RepoExplorer.RepoExplorerOptions.RepositoryRootKey}."
      );
    }

    string repositoryRoot;
    try
    {
      repositoryRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(configured));
    }
    catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
    {
      return RepositoryExplorerResult.FromMessage(configured, $"The repository path {configured} is not a valid path: {exception.Message}");
    }

    if (!Directory.Exists(repositoryRoot))
    {
      return RepositoryExplorerResult.FromMessage(repositoryRoot, $"The repository path {repositoryRoot} does not exist.");
    }

    Stopwatch stopwatch = Stopwatch.StartNew();
    try
    {
      using RepositoryLoad repositoryLoad = await RepositoryLoader.LoadAsync(repositoryRoot, CancellationToken.None).ConfigureAwait(false);
      if (repositoryLoad.Solution is null)
      {
        return RepositoryExplorerResult.FromMessage(repositoryRoot, repositoryLoad.Message ?? $"Nothing to load at {repositoryRoot}.");
      }

      RepositoryMap repositoryMap = await RepositoryMapBuilder.BuildAsync(repositoryRoot, repositoryLoad, CancellationToken.None).ConfigureAwait(false);
      stopwatch.Stop();
      Logger.LogInformation("Repo explorer mapped {RepositoryRoot} in {ElapsedMilliseconds} ms.", repositoryRoot, stopwatch.ElapsedMilliseconds);
      return new RepositoryExplorerResult(repositoryRoot, null, repositoryMap with { LoadTime = stopwatch.Elapsed });
    }
    catch (Exception exception)
    {
      Logger.LogWarning(exception, "Repo explorer could not load {RepositoryRoot}.", repositoryRoot);
      return RepositoryExplorerResult.FromMessage(repositoryRoot, $"Loading the repository at {repositoryRoot} failed: {exception.Message}");
    }
  }
}

public sealed record RepositoryExplorerResult(string? RepositoryRoot, string? Message, RepositoryMap? RepositoryMap)
{
  public static RepositoryExplorerResult FromMessage(string? repositoryRoot, string message) => new(repositoryRoot, message, null);
}
