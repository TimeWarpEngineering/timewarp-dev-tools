#region Purpose
// Fold a tree branch with Left or Right or by clicking a route area row.
#endregion

#region Design
// Folding never selects a node or changes the URL. Project and slice clicks use ToggleNode
// because they also select the row. An explicit Open makes repeated arrow keys harmless.
// AutoOpen lets SetOpen account for branches the current filter opens automatically.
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
