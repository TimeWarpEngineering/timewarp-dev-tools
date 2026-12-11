#region Purpose
// Loads the current repository again, so edits on disk show without a host restart.
#endregion

#region Design
// Reloads the repository the host maps now, which is the chosen one after an Open.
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
        RepoExplorerState.RepositoryExplorerResult = await repositoryExplorer.LatestAsync(repositoryExplorer.ReloadAsync());
        RepoExplorerState.Loading = false;
      }
    }
  }
}
