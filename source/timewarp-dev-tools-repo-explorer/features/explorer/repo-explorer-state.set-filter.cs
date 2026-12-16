#region Purpose
// Narrows the sidebar tree to the projects, slices and types whose name or label holds the typed text.
#endregion

#region Design
// The page dispatches this on every keystroke; RepositoryTreeView applies it at render. Each new
// text starts FilterToggledNodes over, so the tree opens to the new matches; an empty text shows the
// tree as the user left it (ExpandedNodes is never touched here).
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

partial class RepoExplorerState
{
  public static class SetFilterActionSet
  {
    public sealed class Action : IAction
    {
      public Action(string filter)
      {
        Filter = filter ?? "";
      }

      public string Filter { get; }
    }

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private RepoExplorerState RepoExplorerState => Store.GetState<RepoExplorerState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        RepoExplorerState.Filter = action.Filter;
        RepoExplorerState.FilterToggledNodes = [];
        return default;
      }
    }
  }
}
