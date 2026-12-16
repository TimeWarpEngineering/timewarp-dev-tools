#region Purpose
// Opens or closes one project or slice in the sidebar tree, and selects it.
#endregion

#region Design
// With no filter the flip goes to ExpandedNodes; while a filter is set it goes to
// FilterToggledNodes, so clearing the filter brings back the tree from before it (IsOpen). The row
// is one button: a click, Enter or Space opens or closes it and selects it, so the summary names
// what was just opened and no row needs a second control. Like SelectNode it clears a RouteMessage,
// and the page then dispatches NavigateToNode so the URL names the selection.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

partial class RepoExplorerState
{
  public static class ToggleNodeActionSet
  {
    public sealed class Action : IAction
    {
      public Action(string nodeKey)
      {
        NodeKey = nodeKey ?? "";
      }

      public string NodeKey { get; }
    }

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private RepoExplorerState RepoExplorerState => Store.GetState<RepoExplorerState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        string nodeKey = action.NodeKey;
        if (RepoExplorerState.Filtered)
        {
          RepoExplorerState.FilterToggledNodes = Flip(RepoExplorerState.FilterToggledNodes, nodeKey);
        }
        else
        {
          RepoExplorerState.ExpandedNodes = Flip(RepoExplorerState.ExpandedNodes, nodeKey);
        }

        RepoExplorerState.SelectedNodeKey = nodeKey;
        RepoExplorerState.RouteMessage = null;
        return default;
      }

      private static ImmutableHashSet<string> Flip(ImmutableHashSet<string> nodeKeys, string nodeKey) =>
        nodeKeys.Contains(nodeKey) ? nodeKeys.Remove(nodeKey) : nodeKeys.Add(nodeKey);
    }
  }
}
