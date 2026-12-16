#region Purpose
// Copies the running load's stage, project count and elapsed time into the page's state.
#endregion

#region Design
// RepositoryExplorer raises LoadStatusChanged on a worker thread for the current load only; the page
// marshals it onto its circuit and dispatches this. It reads RepositoryLoadStatus again here rather than
// carrying a value in the action, so a dispatch that waited in the circuit's queue shows the latest
// load, the one LatestAsync follows. Only a page that is loading takes it: after Adopt a late event
// changes nothing, so a finished or failed load never gets a progress line back. A null RepositoryLoadStatus
// (the load just finished, Adopt is on its way) keeps the stage on screen.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

partial class RepoExplorerState
{
  public static class RefreshLoadStatusActionSet
  {
    public sealed class Action : IAction;

    public sealed class Handler(IStore store, RepositoryExplorer repositoryExplorer) : StateActionHandler<Action>(store)
    {
      private RepoExplorerState RepoExplorerState => Store.GetState<RepoExplorerState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        bool waiting = RepoExplorerState.RepositoryExplorerResult is null || RepoExplorerState.Loading;
        if (waiting && repositoryExplorer.RepositoryLoadStatus is RepositoryLoadStatus repositoryLoadStatus)
        {
          RepoExplorerState.RepositoryLoadStatus = repositoryLoadStatus;
        }

        return default;
      }
    }
  }
}
