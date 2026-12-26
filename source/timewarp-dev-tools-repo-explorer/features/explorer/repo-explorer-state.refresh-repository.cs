#region Purpose
// Bring an idle circuit up to date after another tab loads a repository.
#endregion

#region Design
// Read the current snapshot on the circuit so queued events cannot restore a replaced load.
// A local load adopts its own result. An idle tab keeps its last good view on failure.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

partial class RepoExplorerState
{
  public static class RefreshRepositoryActionSet
  {
    public sealed class Action : IAction;

    public sealed class Handler(IStore store, RepositoryExplorer repositoryExplorer) : StateActionHandler<Action>(store)
    {
      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        RepoExplorerState repoExplorerState = Store.GetState<RepoExplorerState>();
        repoExplorerState.RecentRepositories = repositoryExplorer.RecentRepositories;
        if (repoExplorerState.Loading || repoExplorerState.RepositoryExplorerResult is not RepositoryExplorerResult shownRepositoryExplorerResult
          || repositoryExplorer.LatestRepositoryExplorerResult is not RepositoryExplorerResult repositoryExplorerResult)
        {
          return default;
        }

        if (repositoryExplorerResult.Generation > shownRepositoryExplorerResult.Generation)
        {
          if (repositoryExplorerResult.RepositoryMap is null && shownRepositoryExplorerResult.RepositoryMap is not null)
          {
            repoExplorerState.FailedRepositoryRoot = repositoryExplorerResult.RepositoryRoot;
          }
          else
          {
            repoExplorerState.Adopt(repositoryExplorerResult, repoExplorerState.RecentRepositories);
          }
        }

        return default;
      }
    }
  }
}
