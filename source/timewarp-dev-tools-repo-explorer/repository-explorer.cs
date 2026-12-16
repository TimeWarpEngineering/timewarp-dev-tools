#region Purpose
// Holds the repository the page maps, loads it, and keeps its map in memory for the page.
#endregion

#region Design
// The first repository is the configured one (AddRepoExplorer(path) or RepoExplorer:RepositoryRoot).
// OpenAsync replaces it with a path the page chose, for the life of the host: the choice is this
// singleton's field, never a settings file. One load per repository until Reload or Open: every
// circuit and the prerender share the same Task, so a browser reload shows the chosen repository.
// The map lives in memory only; nothing is written to disk. A missing path, a path that does not
// exist, and a loader message each become a RepositoryExplorerResult message, and so does a load
// that throws (an unreadable folder included), so the page renders a message and never the shell's
// error panel. A leading ~ is the user's home folder. The load runs on the thread pool so a
// design-time build never blocks the circuit's renderer. LoadTime covers the loader and the map builder.
// Loads can overlap (two Opens, or an Open from another circuit), and a slower earlier load can
// finish last. LatestAsync awaits a started load and then follows Current until the load it awaited
// is still the current one, so a caller never shows a repository that a later choice replaced.
// TestFrameworks rides beside the map, not in it: TestProjectRule reads it from the Solution while
// the load is still open (the map records stay what the map builder makes), keyed by the project's
// relative path, for the page's Hide tests toggle (task 019, decision D4).
#endregion

namespace TimeWarp.DevTools.RepoExplorer;

public sealed class RepositoryExplorer
{
  private readonly Lock GateLock = new();
  private readonly IRepositoryLoader RepositoryLoader;
  private readonly ILogger<RepositoryExplorer> Logger;
  private string? RequestedRoot;
  private Task<RepositoryExplorerResult>? Current;

  public RepositoryExplorer(IOptions<RepoExplorerOptions> repoExplorerOptions, IRepositoryLoader repositoryLoader, ILogger<RepositoryExplorer> logger)
  {
    ArgumentNullException.ThrowIfNull(repoExplorerOptions);
    RepositoryLoader = repositoryLoader ?? throw new ArgumentNullException(nameof(repositoryLoader));
    Logger = logger ?? throw new ArgumentNullException(nameof(logger));
    RequestedRoot = repoExplorerOptions.Value.RepositoryRoot;
  }

  public string? RepositoryRoot
  {
    get
    {
      lock (GateLock)
      {
        return RequestedRoot;
      }
    }
  }

  public Task<RepositoryExplorerResult> GetAsync()
  {
    lock (GateLock)
    {
      string? requestedRoot = RequestedRoot;
      return Current ??= Task.Run(() => LoadAsync(requestedRoot));
    }
  }

  public Task<RepositoryExplorerResult> ReloadAsync()
  {
    lock (GateLock)
    {
      string? requestedRoot = RequestedRoot;
      return Current = Task.Run(() => LoadAsync(requestedRoot));
    }
  }

  public Task<RepositoryExplorerResult> OpenAsync(string? repositoryRoot)
  {
    lock (GateLock)
    {
      RequestedRoot = repositoryRoot?.Trim();
      string? requestedRoot = RequestedRoot;
      return Current = Task.Run(() => LoadAsync(requestedRoot));
    }
  }

  public async Task<RepositoryExplorerResult> LatestAsync(Task<RepositoryExplorerResult> started)
  {
    ArgumentNullException.ThrowIfNull(started);
    Task<RepositoryExplorerResult> awaited = started;
    while (true)
    {
      RepositoryExplorerResult repositoryExplorerResult = await awaited.ConfigureAwait(false);
      Task<RepositoryExplorerResult>? current;
      lock (GateLock)
      {
        current = Current;
      }

      if (current is null || ReferenceEquals(current, awaited))
      {
        return repositoryExplorerResult;
      }

      awaited = current;
    }
  }

  public static string ExpandHome(string path)
  {
    ArgumentNullException.ThrowIfNull(path);
    if (path == "~" || path.StartsWith("~/", StringComparison.Ordinal) || path.StartsWith("~\\", StringComparison.Ordinal))
    {
      string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
      return path.Length == 1 ? home : Path.Combine(home, path[2..]);
    }

    return path;
  }

  private async Task<RepositoryExplorerResult> LoadAsync(string? requestedRoot)
  {
    if (string.IsNullOrWhiteSpace(requestedRoot))
    {
      return RepositoryExplorerResult.FromMessage
      (
        null,
        "No repository is configured. Type a repository path or browse to a folder with a .slnx at its root. " +
        $"A host can pass a repository root to AddRepoExplorer, or set {RepoExplorerOptions.RepositoryRootKey}."
      );
    }

    string repositoryRoot;
    try
    {
      repositoryRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(ExpandHome(requestedRoot)));
    }
    catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
    {
      return RepositoryExplorerResult.FromMessage(requestedRoot, $"The repository path {requestedRoot} is not a valid path: {exception.Message}");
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
      ImmutableDictionary<string, ImmutableArray<string>> testFrameworks = TestProjectRule.ReadFrameworks(repositoryRoot, repositoryLoad.Solution);
      stopwatch.Stop();
      Logger.LogInformation("Repo explorer mapped {RepositoryRoot} in {ElapsedMilliseconds} ms.", repositoryRoot, stopwatch.ElapsedMilliseconds);
      return new RepositoryExplorerResult(repositoryRoot, null, repositoryMap with { LoadTime = stopwatch.Elapsed }) { TestFrameworks = testFrameworks };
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
  public ImmutableDictionary<string, ImmutableArray<string>> TestFrameworks { get; init; } = ImmutableDictionary<string, ImmutableArray<string>>.Empty;

  public static RepositoryExplorerResult FromMessage(string? repositoryRoot, string message) => new(repositoryRoot, message, null);
}
