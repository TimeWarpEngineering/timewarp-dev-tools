#region Purpose
// Holds the repository the page maps, loads it, and keeps its map in memory for the page.
#endregion

#region Design
// A replacement wakes LatestAsync without cancelling the previous load. Completion callbacks read the current snapshot on the circuit.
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
// Progress (task 024): each started load gets a LoadRun beside its Task (StartLocked, under GateLock,
// so the run exists before the load's first report). CurrentLoadRun is the run of Current, the load
// LatestAsync follows, so progress has no second source of truth. A run takes the loader's and the
// map builder's RepositoryLoadProgress reports; only the current run publishes LoadStatusChanged, so
// a load another choice replaced goes quiet and its late reports are dropped. A run's heartbeat
// publishes at once and then every second while the run is unfinished: the first tick makes every
// page waiting on a replaced load show the new load's first stage, and the rest move the elapsed time
// through the design-time build, which reports nothing for most of a minute. The heartbeat runs on a
// pool thread, so an Open never raises the event inline on the circuit that dispatched it. RepositoryLoadStatus is the
// current run's stage, count and elapsed time, and null once it finished. A run's reports and its
// heartbeat arrive on worker threads, so its latest report and Finished are read and written under
// GateLock. The event fires on a worker thread; a page marshals it onto its circuit. Each stage start
// and completion is logged at Information with its elapsed time, which is how the boundaries in task
// 024 were measured.
// Recent repositories (task 022, decision D3 of task 018): RecentRepositories is the roots this host
// run mapped, once each, at most RecentRepositoryLimit, ordered by when each load started, most
// recent first. Every load that brings a map records its root with the generation StartLocked gave it
// (RunAsync, under GateLock), even when another choice replaced it. A late finish slots behind the
// loads that started after it, so a replaced load is listed but does not jump ahead of the choice
// that replaced it, and a root already listed from a later load is not moved. A load that fails leaves the list alone, so a removed
// path stays listed and picking it shows the load's message. The list is this singleton's field only:
// a restart starts it empty, and it is never written to disk, the browser, or the URL (D2). Roots
// compare ordinally on Linux and ignoring case elsewhere, the file systems' usual behavior.
#endregion

namespace TimeWarp.DevTools.RepoExplorer;

public sealed class RepositoryExplorer
{
  private readonly Lock GateLock = new();
  private readonly IRepositoryLoader RepositoryLoader;
  private readonly ILogger<RepositoryExplorer> Logger;
  private string? RequestedRoot;
  private TaskCompletionSource ReplacementTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
  private Task<RepositoryExplorerResult>? Current;
  private LoadRun? CurrentLoadRun;
  private ImmutableArray<RecentRoot> RecentRoots = [];
  private long LoadGeneration;

  public RepositoryExplorer(IOptions<RepoExplorerOptions> repoExplorerOptions, IRepositoryLoader repositoryLoader, ILogger<RepositoryExplorer> logger)
  {
    ArgumentNullException.ThrowIfNull(repoExplorerOptions);
    RepositoryLoader = repositoryLoader ?? throw new ArgumentNullException(nameof(repositoryLoader));
    Logger = logger ?? throw new ArgumentNullException(nameof(logger));
    RequestedRoot = repoExplorerOptions.Value.RepositoryRoot;
  }

  public const int RecentRepositoryLimit = 8;

  public static TimeSpan HeartbeatInterval { get; } = TimeSpan.FromSeconds(1);

  public event Action? LoadStatusChanged;

  public event Action? LoadCompleted;

  internal RepositoryExplorerResult? LatestRepositoryExplorerResult
  {
    get
    {
      lock (GateLock)
      {
        return CurrentLoadRun?.RepositoryExplorerResult;
      }
    }
  }

  public RepositoryLoadStatus? RepositoryLoadStatus
  {
    get
    {
      lock (GateLock)
      {
        return CurrentLoadRun is { Finished: false } loadRun ? loadRun.RepositoryLoadStatus : null;
      }
    }
  }

  public ImmutableArray<string> RecentRepositories
  {
    get
    {
      lock (GateLock)
      {
        return [.. RecentRoots.Select(recentRoot => recentRoot.Root)];
      }
    }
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
      return Current ?? StartLocked();
    }
  }

  public Task<RepositoryExplorerResult> ReloadAsync()
  {
    lock (GateLock)
    {
      return StartLocked();
    }
  }

  public Task<RepositoryExplorerResult> OpenAsync(string? repositoryRoot)
  {
    lock (GateLock)
    {
      RequestedRoot = repositoryRoot?.Trim();
      return StartLocked();
    }
  }

  public async Task<RepositoryExplorerResult> LatestAsync(Task<RepositoryExplorerResult> started)
  {
    ArgumentNullException.ThrowIfNull(started);
    while (true)
    {
      Task replaced;
      lock (GateLock)
      {
        started = Current ?? started;
        replaced = ReplacementTaskCompletionSource.Task;
      }

      if (await Task.WhenAny(started, replaced).ConfigureAwait(false) == started)
      {
        RepositoryExplorerResult repositoryExplorerResult = await started.ConfigureAwait(false);
        lock (GateLock)
        {
          if (ReferenceEquals(replaced, ReplacementTaskCompletionSource.Task))
          {
            return repositoryExplorerResult;
          }
        }
      }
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

  private Task<RepositoryExplorerResult> StartLocked()
  {
    ReplacementTaskCompletionSource.SetResult();
    ReplacementTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    string? requestedRoot = RequestedRoot;
    LoadRun loadRun = new(this, requestedRoot, ++LoadGeneration);
    CurrentLoadRun = loadRun;
    Current = Task.Run(() => RunAsync(requestedRoot, loadRun));
    return Current;
  }

  private async Task<RepositoryExplorerResult> RunAsync(string? requestedRoot, LoadRun loadRun)
  {
    RepositoryExplorerResult? repositoryExplorerResult = null;
    try
    {
      repositoryExplorerResult = (await LoadAsync(requestedRoot, loadRun).ConfigureAwait(false)) with { Generation = loadRun.Generation };
      if (repositoryExplorerResult is { RepositoryMap: not null, RepositoryRoot: string mappedRoot })
      {
        Remember(mappedRoot, loadRun);
      }

      return repositoryExplorerResult;
    }
    finally
    {
      loadRun.Finish(repositoryExplorerResult);
      LoadCompleted?.Invoke();
    }
  }

  private void Remember(string mappedRoot, LoadRun loadRun)
  {
    lock (GateLock)
    {
      if (RecentRoots.Any(recentRoot => recentRoot.Generation > loadRun.Generation && RepositoryRoots.AreEqual(recentRoot.Root, mappedRoot)))
      {
        return;
      }

      RecentRoots =
      [
        .. RecentRoots
          .Where(recentRoot => !RepositoryRoots.AreEqual(recentRoot.Root, mappedRoot))
          .Append(new RecentRoot(mappedRoot, loadRun.Generation))
          .OrderByDescending(recentRoot => recentRoot.Generation)
          .Take(RecentRepositoryLimit)
      ];
    }
  }

  private void Publish(LoadRun loadRun)
  {
    lock (GateLock)
    {
      if (!ReferenceEquals(CurrentLoadRun, loadRun) || loadRun.Finished)
      {
        return;
      }
    }

    LoadStatusChanged?.Invoke();
  }

  private async Task<RepositoryExplorerResult> LoadAsync(string? requestedRoot, LoadRun loadRun)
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
      using RepositoryLoad repositoryLoad = await RepositoryLoader.LoadAsync(repositoryRoot, loadRun, CancellationToken.None).ConfigureAwait(false);
      if (repositoryLoad.Solution is null)
      {
        return RepositoryExplorerResult.FromMessage(repositoryRoot, repositoryLoad.Message ?? $"Nothing to load at {repositoryRoot}.");
      }

      RepositoryMap repositoryMap = await RepositoryMapBuilder.BuildAsync(repositoryRoot, repositoryLoad, loadRun, CancellationToken.None).ConfigureAwait(false);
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

  private sealed class LoadRun : IProgress<RepositoryLoadProgress>
  {
    private readonly RepositoryExplorer RepositoryExplorer;
    private readonly string? RequestedRoot;
    private readonly Stopwatch Stopwatch = Stopwatch.StartNew();
    private readonly Timer HeartbeatTimer;
    private RepositoryLoadProgress LatestRepositoryLoadProgress = RepositoryLoadProgress.Started(RepositoryLoadStage.OpeningSolution);

    public LoadRun(RepositoryExplorer repositoryExplorer, string? requestedRoot, long generation)
    {
      RepositoryExplorer = repositoryExplorer;
      RequestedRoot = requestedRoot;
      Generation = generation;
      HeartbeatTimer = new Timer(_ => RepositoryExplorer.Publish(this), null, TimeSpan.Zero, HeartbeatInterval);
    }

    public long Generation { get; }

    public bool Finished { get; private set; }

    public RepositoryLoadStatus RepositoryLoadStatus => new(RequestedRoot, LatestRepositoryLoadProgress, Stopwatch.Elapsed);

    public void Report(RepositoryLoadProgress value)
    {
      ArgumentNullException.ThrowIfNull(value);
      lock (RepositoryExplorer.GateLock)
      {
        if (Finished)
        {
          return;
        }

        LatestRepositoryLoadProgress = value;
      }

      if (value.Done == 0 || value.Completed)
      {
        RepositoryExplorer.Logger.LogInformation
        (
          "Repo explorer {RepositoryRoot}: {RepositoryLoadStage} {Done} of {Total} at {ElapsedMilliseconds} ms.",
          RequestedRoot,
          value.RepositoryLoadStage,
          value.Done,
          value.Total,
          Stopwatch.ElapsedMilliseconds
        );
      }

      RepositoryExplorer.Publish(this);
    }

    public RepositoryExplorerResult? RepositoryExplorerResult { get; private set; }

    public void Finish(RepositoryExplorerResult? repositoryExplorerResult)
    {
      lock (RepositoryExplorer.GateLock)
      {
        RepositoryExplorerResult = repositoryExplorerResult;
        Finished = true;
      }

      HeartbeatTimer.Dispose();
    }
  }

  private readonly record struct RecentRoot(string Root, long Generation);
}

public sealed record RepositoryExplorerResult(string? RepositoryRoot, string? Message, RepositoryMap? RepositoryMap)
{
  public ImmutableDictionary<string, ImmutableArray<string>> TestFrameworks { get; init; } = ImmutableDictionary<string, ImmutableArray<string>>.Empty;

  internal long Generation { get; init; }

  public static RepositoryExplorerResult FromMessage(string? repositoryRoot, string message) => new(repositoryRoot, message, null);
}
