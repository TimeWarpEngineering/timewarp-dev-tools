#region Purpose
// Loads the current repository again, so edits on disk show without a host restart.
#endregion

#region Design
// Reloads the repository the host maps now, which is the chosen one after an Open.
// The state is read after the await: TimeWarp.State clones the state for each action, so a
// RefreshLoadStatus during the load (task 024) replaces the instance, and a reference taken before
// the await would adopt the result into a state the store no longer holds.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

partial class RepoExplorerState
{
  public static class ReloadRepositoryActionSet
  {
    public sealed class Action : IAction;

    public sealed class Handler(IStore store, RepositoryExplorer repositoryExplorer) : StateActionHandler<Action>(store)
    {
      private RepoExplorerState RepoExplorerState => Store.GetState<RepoExplorerState>();

      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        RepositoryExplorerResult repositoryExplorerResult = await repositoryExplorer.LatestAsync(repositoryExplorer.ReloadAsync());
        RepoExplorerState.Adopt(repositoryExplorerResult, repositoryExplorer.RecentRepositories);
      }
    }
  }
}
