#region Purpose
// Let the map and catalog read one solution even when prerender finishes before the second read.
#endregion

#region Design
// Each plugin starts at most one read between replacements. Capture the generation before queuing
// that read. Open, Reload and full watcher rebuilds retire it even if the new path is invalid.
// Watch before loading. A successful load stays available until the second read or a change.
// Check the input snapshot on handoff too, since watcher events can still be queued.
// Failures and watcher errors retire the generation. The last lease releases a retired workspace.
// Replacements and delayed workers from retired generations read independently.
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

      CurrentGeneration ??= new Generation(repositoryLoader);
      if (replace)
      {
        CurrentGeneration.Retire();
        return repositoryLoader;
      }

      return CurrentGeneration;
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
    private RepositoryInputWatch? RepositoryInputWatch;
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
            RepositoryInputWatch = RepositoryInputWatch.TryStart(repositoryRoot, Retire);
            if (RepositoryInputWatch is null)
            {
              Retired = true;
            }
            else
            {
              PendingLazy = new(() => LoadSharedAsync(repositoryRoot, cancellationToken));
              pendingLazy = PendingLazy;
            }
          }
          else
          {
            if (RepositoryInputWatch!.IsCurrent(repositoryRoot))
            {
              pendingLazy = PendingLazy;
            }

            Retired = true;
          }

          if (pendingLazy is not null)
          {
            Readers++;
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
        RepositoryLoad repositoryLoad = await repositoryLoader.LoadAsync(repositoryRoot, this, cancellationToken).ConfigureAwait(false);
        if (repositoryLoad.Solution is null)
        {
          Retire();
        }

        return repositoryLoad;
      }
      catch
      {
        Retire();
        throw;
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
      if (!Retired)
      {
        return;
      }

      RepositoryInputWatch?.Dispose();
      RepositoryInputWatch = null;
      if (Readers == 0 && PendingLazy is not null)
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
