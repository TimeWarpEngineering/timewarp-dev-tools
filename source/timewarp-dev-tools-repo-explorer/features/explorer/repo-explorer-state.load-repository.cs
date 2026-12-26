#region Purpose
// Shows the repository the host maps now: the configured one, or the one chosen earlier.
#endregion

#region Design
// The page dispatches this when it initializes. RepositoryExplorer shares one load per
// repository. Prerender starts the load and reads only a finished snapshot. Only the circuit
// waits for the latest load, which another tab can replace.
// The state is read after the await: TimeWarp.State clones the state for each action, so a
// RefreshLoadStatus during the load (task 024) replaces the instance, and a reference taken before
// the await would adopt the result into a state the store no longer holds.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

partial class RepoExplorerState
{
  public static class LoadRepositoryActionSet
  {
    public sealed class Action : IAction
    {
      public Action(bool waitForLoad) => WaitForLoad = waitForLoad;

      public bool WaitForLoad { get; }
    }

    public sealed class Handler(IStore store, RepositoryExplorer repositoryExplorer) : StateActionHandler<Action>(store)
    {
      private RepoExplorerState RepoExplorerState => Store.GetState<RepoExplorerState>();

      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        Task<RepositoryExplorerResult> load = repositoryExplorer.GetAsync();
        RepositoryExplorerResult? repositoryExplorerResult = action.WaitForLoad
          ? await repositoryExplorer.LatestAsync(load)
          : repositoryExplorer.LatestRepositoryExplorerResult;
        if (repositoryExplorerResult is not null)
        {
          RepoExplorerState.Adopt(repositoryExplorerResult, repositoryExplorer.RecentRepositories);
        }
      }
    }
  }
}
