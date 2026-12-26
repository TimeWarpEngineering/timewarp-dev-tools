#region Purpose
// Let the map and catalog read one solution, even when the second page opens after the first read.
#endregion

#region Design
// Each plugin starts at most one read between replacements. Capture the generation before queuing
// that read. Open, Reload and full watcher rebuilds retire it even if the new path is invalid.
// The first read leaves a slot for the other plugin. The second consumes the slot, even for a
// different root. Retirement drops the slot but active readers keep the workspace alive.
// A delayed worker from a retired generation can still finish its own read without filling a slot.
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

  private sealed class Generation(IRepositoryLoader repositoryLoader) : IRepositoryLoader
  {
    private readonly Lock GateLock = new();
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
            PendingLazy = new(() => repositoryLoader.LoadAsync(repositoryRoot, progress, cancellationToken));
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
