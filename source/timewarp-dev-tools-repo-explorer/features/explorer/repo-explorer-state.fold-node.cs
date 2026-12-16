#region Purpose
// Opens or closes one project, slice or route area of the sidebar tree from the keyboard (Right
// and Left), without selecting it.
#endregion

#region Design
// Task 023. A click on a project or slice row is ToggleNode, which also selects it and moves the
// URL; a fold from the keyboard only moves the tree, like ToggleArea, so walking the tree with the
// arrow keys adds no history entry and leaves the pane alone. The action names the state it wants
// (Open) rather than a flip, so a repeated key is harmless. AutoOpen is the node's own flag from the
// tree view, which IsOpen needs while a filter is set (SetOpen).
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

partial class RepoExplorerState
{
  public static class FoldNodeActionSet
  {
    public sealed class Action : IAction
    {
      public Action(string nodeKey, bool open, bool autoOpen)
      {
        NodeKey = nodeKey ?? "";
        Open = open;
        AutoOpen = autoOpen;
      }

      public string NodeKey { get; }

      public bool Open { get; }

      public bool AutoOpen { get; }
    }

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private RepoExplorerState RepoExplorerState => Store.GetState<RepoExplorerState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        RepoExplorerState.SetOpen(action.NodeKey, action.AutoOpen, action.Open);
        return default;
      }
    }
  }
}
