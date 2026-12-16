#region Purpose
// Shows the repository the host maps now: the configured one, or the one chosen earlier.
#endregion

#region Design
// The page dispatches this when it initializes. RepositoryExplorer shares one load per
// repository, so the prerender and the circuit read the same map.
// The state is read after the await: TimeWarp.State clones the state for each action, so a
// RefreshLoadStatus during the load (task 024) replaces the instance, and a reference taken before
// the await would adopt the result into a state the store no longer holds.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

partial class RepoExplorerState
{
  public static class LoadRepositoryActionSet
  {
    public sealed class Action : IAction;

    public sealed class Handler(IStore store, RepositoryExplorer repositoryExplorer) : StateActionHandler<Action>(store)
    {
      private RepoExplorerState RepoExplorerState => Store.GetState<RepoExplorerState>();

      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        RepositoryExplorerResult repositoryExplorerResult = await repositoryExplorer.LatestAsync(repositoryExplorer.GetAsync());
        RepoExplorerState.Adopt(repositoryExplorerResult, repositoryExplorer.RecentRepositories);
      }
    }
  }
}
