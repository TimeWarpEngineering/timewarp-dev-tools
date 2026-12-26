#region Purpose
// Let the map and catalog read one solution, when their reads overlap.
#endregion

#region Design
// Each plugin starts at most one read between replacements. Capture the generation before queuing
// that read. Open, Reload and full watcher rebuilds retire it even if the new path is invalid.
// Only an in-flight load can be joined. Completion retires it even on failure. The last reader
// releases the workspace. A delayed worker from a retired generation reads independently.
// Progress has its own lock so replay and reports stay ordered without calling the explorer
// under the generation lock. The explorer can request a replacement while a report is in flight.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Loading;

public sealed class RepositoryLoadOwner(IRepositoryLoader repositoryLoader, IDevToolsPluginRegistry? devToolsPluginRegistry = null) : IDisposable
{
  private readonly Lock GateLock = new();
  private Generation? CurrentGeneration;
  private bool Disposed;

  public IRepositoryLoader Begin(bool replace)
  {
    lock (GateLock)
    {
      ObjectDisposedException.ThrowIf(Disposed, this);
      if (devToolsPluginRegistry is not null && devToolsPluginRegistry.Find(RepoExplorerPlugin.PluginId) is null)
      {
        return repositoryLoader;
      }

      if (replace)
      {
        CurrentGeneration?.Retire();
        CurrentGeneration = null;
      }

      return CurrentGeneration ??= new Generation(repositoryLoader);
    }
  }

  public void Dispose()
  {
    lock (GateLock)
    {
      Disposed = true;
      CurrentGeneration?.Retire();
      CurrentGeneration = null;
    }
  }

  private sealed class Generation(IRepositoryLoader repositoryLoader) : IRepositoryLoader, IProgress<RepositoryLoadProgress>
  {
    private readonly Lock GateLock = new();
    private readonly Lock ProgressLock = new();
    private readonly List<IProgress<RepositoryLoadProgress>> Observers = [];
    private RepositoryLoadProgress? LatestRepositoryLoadProgress;
    private string? Root;
    private Lazy<Task<RepositoryLoad>>? PendingLazy;
    private RepositoryLoad? SharedRepositoryLoad;
    private int Readers;
    private bool Retired;

    public Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken) =>
      LoadAsync(repositoryRoot, null, cancellationToken);

    public async Task<RepositoryLoad> LoadAsync(string repositoryRoot, IProgress<RepositoryLoadProgress>? progress, CancellationToken cancellationToken)
    {
      Lazy<Task<RepositoryLoad>>? pendingLazy = null;
      lock (GateLock)
      {
        if (!Retired)
        {
          if (PendingLazy is null)
          {
            Root = repositoryRoot;
            PendingLazy = new(() => LoadSharedAsync(repositoryRoot, cancellationToken));
          }
          else
          {
            Retired = true;
          }

          if (RepositoryRoots.AreEqual(Root, repositoryRoot))
          {
            Readers++;
            pendingLazy = PendingLazy;
          }

          DisposeIfIdle();
        }
      }

      if (pendingLazy is null)
      {
        return await repositoryLoader.LoadAsync(repositoryRoot, progress, cancellationToken).ConfigureAwait(false);
      }

      try
      {
        if (progress is not null)
        {
          lock (ProgressLock)
          {
            Observers.Add(progress);
            if (LatestRepositoryLoadProgress is not null)
            {
              progress.Report(LatestRepositoryLoadProgress);
            }
          }
        }

        RepositoryLoad repositoryLoad = await pendingLazy.Value.ConfigureAwait(false);
        lock (GateLock)
        {
          SharedRepositoryLoad = repositoryLoad;
        }

        if (repositoryLoad.Solution is not null)
        {
          return RepositoryLoad.FromSolution(repositoryLoad.Solution, repositoryLoad.Source!, repositoryLoad.Diagnostics, new Lease(this));
        }

        Release();
        return repositoryLoad;
      }
      catch
      {
        Release();
        throw;
      }
      finally
      {
        if (progress is not null)
        {
          lock (ProgressLock)
          {
            Observers.Remove(progress);
          }
        }
      }
    }

    public void Report(RepositoryLoadProgress value)
    {
      lock (ProgressLock)
      {
        LatestRepositoryLoadProgress = value;
        foreach (IProgress<RepositoryLoadProgress> progress in Observers)
        {
          progress.Report(value);
        }
      }
    }

    private async Task<RepositoryLoad> LoadSharedAsync(string repositoryRoot, CancellationToken cancellationToken)
    {
      try
      {
        return await repositoryLoader.LoadAsync(repositoryRoot, this, cancellationToken).ConfigureAwait(false);
      }
      finally
      {
        Retire();
      }
    }

    public void Retire()
    {
      lock (GateLock)
      {
        Retired = true;
        DisposeIfIdle();
      }
    }

    private void Release()
    {
      lock (GateLock)
      {
        Readers--;
        DisposeIfIdle();
      }
    }

    private void DisposeIfIdle()
    {
      if (Retired && Readers == 0 && PendingLazy is not null)
      {
        PendingLazy = null;
        SharedRepositoryLoad?.Dispose();
        SharedRepositoryLoad = null;
      }
    }

    private sealed class Lease(Generation generation) : IDisposable
    {
      private Generation? ActiveGeneration = generation;

      public void Dispose() => Interlocked.Exchange(ref ActiveGeneration, null)?.Release();
    }
  }
}
