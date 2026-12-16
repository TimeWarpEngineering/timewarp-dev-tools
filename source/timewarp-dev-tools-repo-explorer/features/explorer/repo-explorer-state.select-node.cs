#region Purpose
// Selects a type or route row in the sidebar tree, so the detail pane shows that type or route.
#endregion

#region Design
// Type and route rows dispatch this; project and slice rows dispatch ToggleNode, which also selects
// (an area row dispatches ToggleArea, which does not). The page then dispatches NavigateToNode, so
// the URL names the selection. Selecting clears a RouteMessage: the pane shows the node, not the
// message of a link that named no node. The selection never changes the filter or the test toggle;
// a selected node they hide still has its pane (NodePath.Find and RoutePath.Find read the whole
// map). Opening the tree down to a node is FollowRoute's work (a link, Back, Forward).
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

partial class RepoExplorerState
{
  public static class SelectNodeActionSet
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
        RepoExplorerState.SelectedNodeKey = action.NodeKey;
        RepoExplorerState.RouteMessage = null;
        return default;
      }
    }
  }
}
