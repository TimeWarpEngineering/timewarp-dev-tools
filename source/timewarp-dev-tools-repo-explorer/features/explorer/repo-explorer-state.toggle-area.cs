#region Purpose
// Opens or closes one area of the sidebar tree's Routes group.
#endregion

#region Design
// Task 021. An area is a folder of routes with no pane and no URL, so unlike ToggleNode this does
// not select: the pane and the URL stay on the node they show. The flip goes where ToggleNode's
// does (ExpandedNodes with no filter, FilterToggledNodes while a filter is set), so IsOpen reads an
// area the way it reads a project or a slice.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

partial class RepoExplorerState
{
  public static class ToggleAreaActionSet
  {
    public sealed class Action : IAction
    {
      public Action(string areaKey)
      {
        AreaKey = areaKey ?? "";
      }

      public string AreaKey { get; }
    }

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private RepoExplorerState RepoExplorerState => Store.GetState<RepoExplorerState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        string areaKey = action.AreaKey;
        if (RepoExplorerState.Filtered)
        {
          RepoExplorerState.FilterToggledNodes = Flip(RepoExplorerState.FilterToggledNodes, areaKey);
        }
        else
        {
          RepoExplorerState.ExpandedNodes = Flip(RepoExplorerState.ExpandedNodes, areaKey);
        }

        return default;
      }

      private static ImmutableHashSet<string> Flip(ImmutableHashSet<string> nodeKeys, string nodeKey) =>
        nodeKeys.Contains(nodeKey) ? nodeKeys.Remove(nodeKey) : nodeKeys.Add(nodeKey);
    }
  }
}
