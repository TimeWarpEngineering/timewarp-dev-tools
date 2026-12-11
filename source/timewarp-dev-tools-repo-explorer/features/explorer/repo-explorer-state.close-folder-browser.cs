#region Purpose
// Closes the browse control without changing the repository.
#endregion

#region Design
// Only clears the listing; the map on the page stays as it was.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

partial class RepoExplorerState
{
  public static class CloseFolderBrowserActionSet
  {
    public sealed class Action : IAction;

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private RepoExplorerState RepoExplorerState => Store.GetState<RepoExplorerState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        RepoExplorerState.FolderListing = null;
        return default;
      }
    }
  }
}
