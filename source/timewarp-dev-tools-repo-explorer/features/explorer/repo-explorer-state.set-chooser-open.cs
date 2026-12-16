#region Purpose
// Opens or closes the Change repository popover in the repository bar.
#endregion

#region Design
// Closing it also closes the browse control inside it. A load that maps a repository closes it too
// (Adopt). With no map on screen the page shows the chooser in place, without this popover.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

partial class RepoExplorerState
{
  public static class SetChooserOpenActionSet
  {
    public sealed class Action : IAction
    {
      public Action(bool open)
      {
        Open = open;
      }

      public bool Open { get; }
    }

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private RepoExplorerState RepoExplorerState => Store.GetState<RepoExplorerState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        RepoExplorerState.ChooserOpen = action.Open;
        if (!action.Open)
        {
          RepoExplorerState.FolderListing = null;
        }

        return default;
      }
    }
  }
}
