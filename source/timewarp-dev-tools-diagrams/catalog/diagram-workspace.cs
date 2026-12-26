#region Purpose
// Loads the Diagrams catalog from the shared solution, and live-reloads it from disk.
#endregion

#region Design
// During the initial load the readers have yet to declare their dependencies.
// A replacement wakes LatestAsync without cancelling the previous load. Completion callbacks read the current snapshot on the circuit.
// Circuits and prerender share one load. OpenAsync replaces the configured repository in memory.
// LatestAsync follows replacements. Missing paths, missing solutions and loader errors become page messages.
// When the root has a .slnx, a recursive watcher starts before requesting the catalog.
// The owner watches before loading so the catalog can reuse an unchanged solution after the map finishes.
// After DiagramsOptions.DebounceMilliseconds without events, DiagramCatalogBuilder.RereadChanges applies
// the changed .cs files together. Folder events remove old entries, refresh the compiled files under
// the folder and scan the new subtree for models.
// Solution edits and project additions, removals or moves rebuild the catalog to refresh project paths.
// Other project, props and targets edits redraw the solution diagrams. Editors
// that save through a temp file and a rename raise Renamed, which counts as a change of the target.
// The new catalog replaces Snapshot and CatalogChanged fires on the timer thread; the page marshals
// it onto its circuit and dispatches a TimeWarp.State action. Start, StopWatching and StartWatching run with
// GateLock held. Events queue during a load. After failure, a solution or project edit retries the load. ReloadLock runs one re-read
// at a time: an event during a re-read restarts the timer, and its callback waits for the first. A generation number drops a timer that
// belongs to a repository the page has since left. The watcher is disposed when another repository
// is opened or reloaded, and when the container disposes this singleton at shutdown. A watcher that
// cannot start (an inotify limit, say) leaves the catalog drawn, with LiveReloadMessage saying why.
// A running watcher failure publishes a newer catalog with a warning. A buffer overflow also starts
// a full reload because events may have been lost.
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
  private readonly HashSet<string> PendingFolders = new(StringComparer.Ordinal);
  private string? WatchProblem;
  private bool Overflow;
  private string? RequestedRoot;
  private TaskCompletionSource ReplacementTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
  private Task<DiagramCatalogResult>? Current;
  private DiagramCatalogResult? SnapshotDiagramCatalogResult;
  private FileSystemWatcher? FileSystemWatcher;
  private Timer? DebounceTimer;
  private bool PendingSolution;
  private bool PendingReload;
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
      return Current ??= Start(RequestedRoot, replace: false);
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

  private Task<DiagramCatalogResult> Start(string? requestedRoot, bool replace = true)
  {
    ReplacementTaskCompletionSource.SetResult();
    ReplacementTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    StopWatching();
    WatchProblem = null;
    Overflow = false;
    SnapshotDiagramCatalogResult = null;
    long generation = ++Generation;
    IRepositoryLoader repositoryLoader = DiagramCatalogBuilder.Begin(replace);
    return Task.Run(async () =>
    {
      DiagramCatalogResult diagramCatalogResult = await LoadAsync(requestedRoot, generation, repositoryLoader).ConfigureAwait(false);
      Publish(diagramCatalogResult);
      return diagramCatalogResult;
    });
  }

  private async Task<DiagramCatalogResult> LoadAsync(string? requestedRoot, long generation, IRepositoryLoader repositoryLoader)
  {
    DiagramCatalogResult diagramCatalogResult = (await BuildAsync(requestedRoot, generation, repositoryLoader).ConfigureAwait(false)) with { Generation = generation };
    lock (GateLock)
    {
      if (generation != Generation || Disposed)
      {
        return diagramCatalogResult;
      }

      if (WatchProblem is not null)
      {
        diagramCatalogResult = WithWarning(diagramCatalogResult);
      }

      SnapshotDiagramCatalogResult = diagramCatalogResult;
      if (PendingPaths.Count > 0 || PendingFolders.Count > 0 || PendingSolution)
      {
        DebounceTimer?.Change(Debounce, Timeout.InfiniteTimeSpan);
      }
    }

    return diagramCatalogResult;
  }

  private async Task<DiagramCatalogResult> BuildAsync(string? requestedRoot, long generation, IRepositoryLoader repositoryLoader)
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
      if (Directory.EnumerateFiles(repositoryRoot, SolutionRepositoryLoader.SolutionPattern, SearchOption.TopDirectoryOnly).Any())
      {
        lock (GateLock)
        {
          if (generation == Generation && !Disposed)
          {
            StartWatching(repositoryRoot, generation);
          }
        }
      }

      long version = Interlocked.Increment(ref Version);
      DiagramCatalogResult diagramCatalogResult = await DiagramCatalogBuilder.BuildAsync(repositoryRoot, version, repositoryLoader, CancellationToken.None).ConfigureAwait(false);
      Logger.LogInformation("Diagrams read {RepositoryRoot}: {Count} diagrams.", repositoryRoot, diagramCatalogResult.DiagramCatalog?.Entries.Length ?? 0);
      return diagramCatalogResult;
    }
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
      Logger.LogWarning(exception, "Diagrams could not load {RepositoryRoot}.", repositoryRoot);
      return DiagramCatalogResult.FromMessage(repositoryRoot, $"Loading the repository at {repositoryRoot} failed: {exception.Message}");
    }
  }

  private void StartWatching(string repositoryRoot, long generation)
  {
    try
    {
      FileSystemWatcher fileSystemWatcher = new(repositoryRoot)
      {
        IncludeSubdirectories = true,
        NotifyFilter = NotifyFilters.DirectoryName | NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.CreationTime,
      };
      fileSystemWatcher.Changed += (_, fileSystemEventArgs) => OnFileEvent(fileSystemEventArgs, generation);
      fileSystemWatcher.Created += (_, fileSystemEventArgs) => OnFileEvent(fileSystemEventArgs, generation);
      fileSystemWatcher.Deleted += (_, fileSystemEventArgs) => OnFileEvent(fileSystemEventArgs, generation);
      fileSystemWatcher.Renamed += (_, renamedEventArgs) => OnFileEvent(renamedEventArgs, generation);
      fileSystemWatcher.Error += (_, errorEventArgs) => OnWatcherError(errorEventArgs.GetException(), generation);
      FileSystemWatcher = fileSystemWatcher;
      DebounceTimer = new Timer(_ => OnDebounced(generation), null, Timeout.Infinite, Timeout.Infinite);
      fileSystemWatcher.EnableRaisingEvents = true;
    }
    catch (Exception exception) when (exception is IOException or ArgumentException or UnauthorizedAccessException or PlatformNotSupportedException)
    {
      Logger.LogWarning(exception, "Diagrams could not watch {RepositoryRoot}; live reload is off.", repositoryRoot);
      StopWatching();
      WatchProblem = $"Live reload is off: the file watcher could not start ({exception.Message}). Use Reload after an edit.";
    }
  }

  private DiagramCatalogResult WithWarning(DiagramCatalogResult diagramCatalogResult) =>
    diagramCatalogResult.DiagramCatalog is DiagramCatalog diagramCatalog
      ? diagramCatalogResult with { DiagramCatalog = diagramCatalog with { LiveReloadMessage = WatchProblem, Version = Interlocked.Increment(ref Version) } }
      : diagramCatalogResult with { Message = $"{diagramCatalogResult.Message} {WatchProblem}" };

  private void OnWatcherError(Exception exception, long generation)
  {
    DiagramCatalogResult updatedDiagramCatalogResult;
    lock (GateLock)
    {
      if (generation != Generation || FileSystemWatcher is null)
      {
        return;
      }

      Logger.LogWarning(exception, "Diagrams file watcher error for {RepositoryRoot}.", FileSystemWatcher.Path);
      StopWatching();
      Overflow = exception is InternalBufferOverflowException;
      WatchProblem = Overflow
        ? "Live reload missed changes. Reloading the repository."
        : $"Live reload is off: the file watcher failed ({exception.Message}). Use Reload after an edit.";
      if (SnapshotDiagramCatalogResult is null)
      {
        return;
      }

      updatedDiagramCatalogResult = WithWarning(SnapshotDiagramCatalogResult);
      SnapshotDiagramCatalogResult = updatedDiagramCatalogResult;
    }

    Publish(updatedDiagramCatalogResult);
  }

  private void Publish(DiagramCatalogResult diagramCatalogResult)
  {
    CatalogChanged?.Invoke(diagramCatalogResult);
    lock (GateLock)
    {
      if (Overflow && !Disposed && ReferenceEquals(diagramCatalogResult, SnapshotDiagramCatalogResult))
      {
        Current = Start(RequestedRoot);
      }
    }
  }

  private void StopWatching()
  {
    FileSystemWatcher?.Dispose();
    FileSystemWatcher = null;
    DebounceTimer?.Dispose();
    DebounceTimer = null;
    PendingPaths.Clear();
    PendingFolders.Clear();
    PendingSolution = false;
    PendingReload = false;
  }

  private void OnFileEvent(FileSystemEventArgs fileSystemEventArgs, long generation)
  {
    lock (GateLock)
    {
      if (generation != Generation || FileSystemWatcher is null || DebounceTimer is null)
      {
        return;
      }

      string root = FileSystemWatcher.Path;
      bool queued = fileSystemEventArgs is RenamedEventArgs renamedEventArgs
        && QueuePath(root, renamedEventArgs.OldFullPath, WatcherChangeTypes.Deleted);

      queued |= QueuePath(root, fileSystemEventArgs.FullPath, fileSystemEventArgs.ChangeType);
      if (queued && SnapshotDiagramCatalogResult is not null)
      {
        DebounceTimer.Change(Debounce, Timeout.InfiniteTimeSpan);
      }
    }
  }

  private bool QueuePath(string root, string path, WatcherChangeTypes watcherChangeTypes)
  {
    bool folder = watcherChangeTypes == WatcherChangeTypes.Deleted || (watcherChangeTypes != WatcherChangeTypes.Changed && Directory.Exists(path));
    if (folder && DiagramCatalogBuilder.IsModelFolder(root, path))
    {
      PendingFolders.Add(path);
      if (watcherChangeTypes != WatcherChangeTypes.Deleted)
      {
        return true;
      }
    }

    bool dependency = SnapshotDiagramCatalogResult is null
      || SnapshotDiagramCatalogResult.DiagramCatalog?.Entries.Any(diagramEntry => diagramEntry.DependencyPaths.Contains(path)) == true;
    if (dependency || DiagramCatalogBuilder.IsModelFile(root, path))
    {
      PendingPaths.Add(path);
    }

    if (SolutionExtensions.Any(extension => path.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
      && !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
    {
      PendingSolution = true;
      PendingReload |= path.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase)
        || (watcherChangeTypes != WatcherChangeTypes.Changed && path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase));
      return true;
    }

    return PendingPaths.Contains(path) || PendingFolders.Contains(path);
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
    HashSet<string> paths;
    string[] folders;
    bool solution;
    bool reload;
    DiagramCatalogResult? diagramCatalogResult;
    lock (GateLock)
    {
      if (generation != Generation || Disposed)
      {
        return;
      }

      if (PendingSolution && SnapshotDiagramCatalogResult is { DiagramCatalog: null })
      {
        Current = Start(RequestedRoot);
        return;
      }

      paths = new(PendingPaths, StringComparer.Ordinal);
      folders = [.. PendingFolders];
      PendingFolders.Clear();
      solution = PendingSolution;
      reload = PendingReload;
      PendingReload = false;
      PendingPaths.Clear();
      PendingSolution = false;
      diagramCatalogResult = SnapshotDiagramCatalogResult;
    }

    if (diagramCatalogResult?.DiagramCatalog is not DiagramCatalog diagramCatalog)
    {
      return;
    }

    try
    {
      foreach (string folder in folders)
      {
        if (reload || diagramCatalog.ProjectPaths.Any(projectPath => DiagramCatalogBuilder.IsUnder(folder, projectPath)))
        {
          reload = true;
          break;
        }

        paths.UnionWith(diagramCatalog.Entries.SelectMany(diagramEntry => diagramEntry.DependencyPaths)
          .Where(path => DiagramCatalogBuilder.IsUnder(folder, path)));
        paths.UnionWith(diagramCatalog.Entries.Where(diagramEntry => !diagramEntry.IsSolutionDiagram)
          .Select(diagramEntry => diagramEntry.FilePath).OfType<string>().Where(path => DiagramCatalogBuilder.IsUnder(folder, path)));
        paths.UnionWith(diagramCatalog.Compilations.SelectMany(compilation => compilation.SyntaxTrees)
          .Select(syntaxTree => syntaxTree.FilePath).Where(path => DiagramCatalogBuilder.IsUnder(folder, path)));
        try
        {
          reload = DiagramFolderScan.CollectModelsUntilProject(diagramCatalog, folder, paths);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
          Logger.LogWarning(exception, "Diagrams could not scan {Folder}.", folder);
        }
      }

      if (reload)
      {
        lock (GateLock)
        {
          if (!Disposed && generation == Generation && ReferenceEquals(diagramCatalogResult, SnapshotDiagramCatalogResult))
          {
            Current = Start(RequestedRoot);
          }
        }

        return;
      }

      diagramCatalog = DiagramCatalogBuilder.RereadChanges(diagramCatalog, paths, solution, Interlocked.Increment(ref Version));
    }
    catch (Exception exception)
    {
      Logger.LogWarning(exception, "Diagrams could not re-read {Paths}.", string.Join(", ", paths));
      return;
    }

    if (ReferenceEquals(diagramCatalog, diagramCatalogResult.DiagramCatalog))
    {
      return;
    }

    DiagramCatalogResult updatedDiagramCatalogResult = diagramCatalogResult with { DiagramCatalog = diagramCatalog };
    lock (GateLock)
    {
      if (generation != Generation || Disposed || !ReferenceEquals(diagramCatalogResult, SnapshotDiagramCatalogResult))
      {
        return;
      }

      SnapshotDiagramCatalogResult = updatedDiagramCatalogResult;
    }

    Logger.LogInformation("Diagrams live reload: {Count} file(s) re-read, version {Version}.", paths.Count + (solution ? 1 : 0), diagramCatalog.Version);
    CatalogChanged?.Invoke(updatedDiagramCatalogResult);
  }
}
