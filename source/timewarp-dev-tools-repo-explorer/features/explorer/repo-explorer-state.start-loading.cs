#region Purpose
// Marks a load as running so the page shows the loading line before a long workspace load.
#endregion

#region Design
// The page dispatches this first and the load second. Each dispatch re-renders the page, so the
// loading line shows while the second one runs. It clears RepositoryLoadStatus, so the line starts
// without the previous load's stage until the new load reports (task 024).
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

partial class RepoExplorerState
{
  public static class StartLoadingActionSet
  {
    public sealed class Action : IAction;

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private RepoExplorerState RepoExplorerState => Store.GetState<RepoExplorerState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        RepoExplorerState.Loading = true;
        RepoExplorerState.RepositoryLoadStatus = null;
        return default;
      }
    }
  }
}
