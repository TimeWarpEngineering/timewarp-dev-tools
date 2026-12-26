#region Purpose
// Holds the repository the Diagrams page draws, loads its catalog, and live-reloads it from disk.
#endregion

#region Design
// A replacement wakes LatestAsync without cancelling the previous load. Completion callbacks read the current snapshot on the circuit.
// The same shape as the Repo Explorer's RepositoryExplorer: the first repository is the configured
// one, OpenAsync replaces it for the life of the host (in memory only), one load per repository is
// shared by every circuit and the prerender, and LatestAsync follows a later Open so a slow earlier
// load never wins. A missing path, a folder without a .slnx, and a load that throws each become a
// DiagramCatalogResult message, so the page renders a message and never the shell's error panel.
// Live reload: after a load, one FileSystemWatcher watches the repository root (subfolders
// included). Events are debounced (DiagramsOptions.DebounceMilliseconds): the timer restarts on
// each event and, when it fires, the changed .cs files are re-read one by one (DiagramCatalogBuilder.
// Reread) and a project, solution or props change redraws the solution diagrams. Editors
// that save through a temp file and a rename raise Renamed, which counts as a change of the target.
// The new catalog replaces Snapshot and CatalogChanged fires on the timer thread; the page marshals
// it onto its circuit and dispatches a TimeWarp.State action. Start, StopWatching and StartWatching run with
// GateLock held; StartWatching returns why live reload is off, or null. ReloadLock runs one re-read
// at a time: an event during a re-read restarts the timer, and its callback waits for the first. A generation number drops a timer that
// belongs to a repository the page has since left. The watcher is disposed when another repository
// is opened or reloaded, and when the container disposes this singleton at shutdown. A watcher that
// cannot start (an inotify limit, say) leaves the catalog drawn, with LiveReloadMessage saying why.
#endregion

namespace TimeWarp.DevTools.Diagrams.Catalog;

public sealed class DiagramWorkspace : IDisposable
{
  private static readonly string[] SolutionExtensions = [".csproj", ".slnx", ".props", ".targets"];

  private readonly Lock GateLock = new();
  private readonly Lock ReloadLock = new();
  private readonly DiagramCatalogBuilder DiagramCatalogBuilder;
  private readonly ILogger<DiagramWorkspace> Logger;
  private readonly TimeSpan Debounce;
  private readonly HashSet<string> PendingPaths = new(StringComparer.Ordinal);
  private string? RequestedRoot;
  private TaskCompletionSource ReplacementTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
  private Task<DiagramCatalogResult>? Current;
  private DiagramCatalogResult? SnapshotDiagramCatalogResult;
  private FileSystemWatcher? FileSystemWatcher;
  private Timer? DebounceTimer;
  private bool PendingSolution;
  private long Generation;
  private long Version;
  private bool Disposed;

  public DiagramWorkspace(IOptions<DiagramsOptions> diagramsOptions, DiagramCatalogBuilder diagramCatalogBuilder, ILogger<DiagramWorkspace> logger)
  {
    ArgumentNullException.ThrowIfNull(diagramsOptions);
    DiagramCatalogBuilder = diagramCatalogBuilder ?? throw new ArgumentNullException(nameof(diagramCatalogBuilder));
    Logger = logger ?? throw new ArgumentNullException(nameof(logger));
    RequestedRoot = diagramsOptions.Value.RepositoryRoot;
    Debounce = TimeSpan.FromMilliseconds(Math.Max(0, diagramsOptions.Value.DebounceMilliseconds));
  }

  public event Action<DiagramCatalogResult>? CatalogChanged;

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

  public DiagramCatalogResult? LatestDiagramCatalogResult
  {
    get
    {
      lock (GateLock)
      {
        return SnapshotDiagramCatalogResult;
      }
    }
  }

  public bool IsWatching
  {
    get
    {
      lock (GateLock)
      {
        return FileSystemWatcher is not null;
      }
    }
  }

  public Task<DiagramCatalogResult> GetAsync()
  {
    lock (GateLock)
    {
      return Current ??= Start(RequestedRoot);
    }
  }

  public Task<DiagramCatalogResult> ReloadAsync()
  {
    lock (GateLock)
    {
      return Current = Start(RequestedRoot);
    }
  }

  public Task<DiagramCatalogResult> OpenAsync(string? repositoryRoot)
  {
    lock (GateLock)
    {
      RequestedRoot = repositoryRoot?.Trim();
      return Current = Start(RequestedRoot);
    }
  }

  public async Task<DiagramCatalogResult> LatestAsync(Task<DiagramCatalogResult> started)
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
        DiagramCatalogResult diagramCatalogResult = await started.ConfigureAwait(false);
        lock (GateLock)
        {
          if (ReferenceEquals(replaced, ReplacementTaskCompletionSource.Task))
          {
            return SnapshotDiagramCatalogResult ?? diagramCatalogResult;
          }
        }
      }
    }
  }

  public void Dispose()
  {
    lock (GateLock)
    {
      Disposed = true;
      StopWatching();
    }
  }

  private Task<DiagramCatalogResult> Start(string? requestedRoot)
  {
    ReplacementTaskCompletionSource.SetResult();
    ReplacementTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    StopWatching();
    SnapshotDiagramCatalogResult = null;
    long generation = ++Generation;
    return Task.Run(async () =>
    {
      DiagramCatalogResult diagramCatalogResult = await LoadAsync(requestedRoot, generation).ConfigureAwait(false);
      CatalogChanged?.Invoke(diagramCatalogResult);
      return diagramCatalogResult;
    });
  }

  private async Task<DiagramCatalogResult> LoadAsync(string? requestedRoot, long generation)
  {
    DiagramCatalogResult diagramCatalogResult = (await BuildAsync(requestedRoot).ConfigureAwait(false)) with { Generation = generation };
    lock (GateLock)
    {
      if (generation != Generation || Disposed)
      {
        return diagramCatalogResult;
      }

      if (diagramCatalogResult.DiagramCatalog is DiagramCatalog diagramCatalog)
      {
        string? watchProblem = StartWatching(diagramCatalog.RepositoryRoot, generation);
        if (watchProblem is not null)
        {
          diagramCatalogResult = diagramCatalogResult with { DiagramCatalog = diagramCatalog with { LiveReloadMessage = watchProblem } };
        }
      }

      SnapshotDiagramCatalogResult = diagramCatalogResult;
    }

    return diagramCatalogResult;
  }

  private async Task<DiagramCatalogResult> BuildAsync(string? requestedRoot)
  {
    if (string.IsNullOrWhiteSpace(requestedRoot))
    {
      return DiagramCatalogResult.FromMessage
      (
        null,
        "No repository is configured. Type a repository path or browse to a folder with a .slnx at its root. " +
        $"A host can pass a repository root to AddDiagrams, or set {DiagramsOptions.RepositoryRootKey}."
      );
    }

    string repositoryRoot;
    try
    {
      repositoryRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(TimeWarp.DevTools.RepoExplorer.RepositoryExplorer.ExpandHome(requestedRoot)));
    }
    catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
    {
      return DiagramCatalogResult.FromMessage(requestedRoot, $"The repository path {requestedRoot} is not a valid path: {exception.Message}");
    }

    if (!Directory.Exists(repositoryRoot))
    {
      return DiagramCatalogResult.FromMessage(repositoryRoot, $"The repository path {repositoryRoot} does not exist.");
    }

    try
    {
      long version = Interlocked.Increment(ref Version);
      DiagramCatalogResult diagramCatalogResult = await DiagramCatalogBuilder.BuildAsync(repositoryRoot, version, CancellationToken.None).ConfigureAwait(false);
      Logger.LogInformation("Diagrams read {RepositoryRoot}: {Count} diagrams.", repositoryRoot, diagramCatalogResult.DiagramCatalog?.Entries.Length ?? 0);
      return diagramCatalogResult;
    }
    catch (Exception exception)
    {
      Logger.LogWarning(exception, "Diagrams could not load {RepositoryRoot}.", repositoryRoot);
      return DiagramCatalogResult.FromMessage(repositoryRoot, $"Loading the repository at {repositoryRoot} failed: {exception.Message}");
    }
  }

  private string? StartWatching(string repositoryRoot, long generation)
  {
    try
    {
      FileSystemWatcher fileSystemWatcher = new(repositoryRoot)
      {
        IncludeSubdirectories = true,
        NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.CreationTime,
      };
      fileSystemWatcher.Changed += (_, fileSystemEventArgs) => OnFileEvent(fileSystemEventArgs.FullPath, generation);
      fileSystemWatcher.Created += (_, fileSystemEventArgs) => OnFileEvent(fileSystemEventArgs.FullPath, generation);
      fileSystemWatcher.Deleted += (_, fileSystemEventArgs) => OnFileEvent(fileSystemEventArgs.FullPath, generation);
      fileSystemWatcher.Renamed += (_, renamedEventArgs) =>
      {
        OnFileEvent(renamedEventArgs.OldFullPath, generation);
        OnFileEvent(renamedEventArgs.FullPath, generation);
      };
      fileSystemWatcher.Error += (_, errorEventArgs) => Logger.LogWarning(errorEventArgs.GetException(), "Diagrams file watcher error for {RepositoryRoot}.", repositoryRoot);
      fileSystemWatcher.EnableRaisingEvents = true;
      FileSystemWatcher = fileSystemWatcher;
      DebounceTimer = new Timer(_ => OnDebounced(generation), null, Timeout.Infinite, Timeout.Infinite);
      return null;
    }
    catch (Exception exception) when (exception is IOException or ArgumentException or UnauthorizedAccessException or PlatformNotSupportedException)
    {
      Logger.LogWarning(exception, "Diagrams could not watch {RepositoryRoot}; live reload is off.", repositoryRoot);
      StopWatching();
      return $"Live reload is off: the file watcher could not start ({exception.Message}). Use Reload after an edit.";
    }
  }

  private void StopWatching()
  {
    FileSystemWatcher?.Dispose();
    FileSystemWatcher = null;
    DebounceTimer?.Dispose();
    DebounceTimer = null;
    PendingPaths.Clear();
    PendingSolution = false;
  }

  private void OnFileEvent(string fullPath, long generation)
  {
    lock (GateLock)
    {
      if (generation != Generation || DebounceTimer is null || SnapshotDiagramCatalogResult?.DiagramCatalog is not DiagramCatalog diagramCatalog)
      {
        return;
      }

      if (DiagramCatalogBuilder.IsModelFile(diagramCatalog.RepositoryRoot, fullPath))
      {
        PendingPaths.Add(fullPath);
      }
      else if (SolutionExtensions.Any(extension => fullPath.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
        && !fullPath.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
      {
        PendingSolution = true;
      }
      else
      {
        return;
      }

      DebounceTimer.Change(Debounce, Timeout.InfiniteTimeSpan);
    }
  }

  private void OnDebounced(long generation)
  {
    lock (ReloadLock)
    {
      Reread(generation);
    }
  }

  private void Reread(long generation)
  {
    string[] paths;
    bool solution;
    DiagramCatalogResult? diagramCatalogResult;
    lock (GateLock)
    {
      if (generation != Generation)
      {
        return;
      }

      paths = [.. PendingPaths.Order(StringComparer.Ordinal)];
      solution = PendingSolution;
      PendingPaths.Clear();
      PendingSolution = false;
      diagramCatalogResult = SnapshotDiagramCatalogResult;
    }

    if (diagramCatalogResult?.DiagramCatalog is not DiagramCatalog diagramCatalog || (paths.Length == 0 && !solution))
    {
      return;
    }

    try
    {
      foreach (string path in paths)
      {
        diagramCatalog = DiagramCatalogBuilder.Reread(diagramCatalog, path, Interlocked.Increment(ref Version));
      }

      if (solution)
      {
        diagramCatalog = DiagramCatalogBuilder.RereadSolution(diagramCatalog, Interlocked.Increment(ref Version));
      }
    }
    catch (Exception exception)
    {
      Logger.LogWarning(exception, "Diagrams could not re-read {Paths}.", string.Join(", ", paths));
      return;
    }

    DiagramCatalogResult updatedDiagramCatalogResult = diagramCatalogResult with { DiagramCatalog = diagramCatalog };
    lock (GateLock)
    {
      if (generation != Generation)
      {
        return;
      }

      SnapshotDiagramCatalogResult = updatedDiagramCatalogResult;
    }

    Logger.LogInformation("Diagrams live reload: {Count} file(s) re-read, version {Version}.", paths.Length + (solution ? 1 : 0), diagramCatalog.Version);
    CatalogChanged?.Invoke(updatedDiagramCatalogResult);
  }
}
