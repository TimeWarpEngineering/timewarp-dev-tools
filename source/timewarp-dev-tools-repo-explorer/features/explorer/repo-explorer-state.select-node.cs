#region Purpose
// Selects a tree node, so the detail pane shows its one-line summary above the overview.
#endregion

#region Design
// Type rows dispatch this; project and slice rows dispatch ToggleNode, which also selects. Reveal
// (the routes table's handler link) also opens the type's project and slice, with no filter set, so
// the type's row shows in the tree. The selection never changes the filter or the test toggle; a
// selected node they hide still has its summary (NodeSummary.Find reads the whole map).
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

partial class RepoExplorerState
{
  public static class SelectNodeActionSet
  {
    public sealed class Action : IAction
    {
      public Action(string nodeKey, bool reveal)
      {
        NodeKey = nodeKey ?? "";
        Reveal = reveal;
      }

      public string NodeKey { get; }

      public bool Reveal { get; }
    }

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private RepoExplorerState RepoExplorerState => Store.GetState<RepoExplorerState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        RepoExplorerState.SelectedNodeKey = action.NodeKey;
        if (action.Reveal && NodeSummary.PathOf(RepoExplorerState.RepositoryExplorerResult?.RepositoryMap, action.NodeKey) is (string projectKey, string sliceKey))
        {
          RepoExplorerState.ExpandedNodes = RepoExplorerState.ExpandedNodes.Add(projectKey).Add(sliceKey);
        }

        return default;
      }
    }
  }
}
