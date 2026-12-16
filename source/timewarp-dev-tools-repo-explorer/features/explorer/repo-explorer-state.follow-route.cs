#region Purpose
// Shows the node the URL names: selects it and opens the sidebar tree down to it, or records the
// message for a URL that names no node of the map.
#endregion

#region Design
// Task 020. The page dispatches this when the plugin sub-path differs from RouteSubPath and a map is
// on screen: on a cold load once the map is in (the loading line shows until then), after a tree
// click's navigation lands, on Back and Forward, and after a reload. NodeRoute.Match reads the map
// the host holds now (D2: the URL never names a repository, and following it loads nothing).
// The overview (empty sub-path) clears the selection. A node's project and slice are added to
// ExpandedNodes, its ancestors only, so the node's row shows in the unfiltered tree and a project the
// user closed by clicking it stays closed when its own URL arrives. A node in a test project turns
// Hide tests off, else its row could not show. An unknown node keeps the tree as it is and clears
// the selection, so no row claims to be the pane on screen.
// Task 021: a route link selects the route (its RoutePath key) and adds its area to ExpandedNodes,
// so the route's row shows in the unfiltered tree's Routes group. Hide tests does not apply to it.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

partial class RepoExplorerState
{
  public static class FollowRouteActionSet
  {
    public sealed class Action : IAction
    {
      public Action(string subPath)
      {
        SubPath = subPath ?? "";
      }

      public string SubPath { get; }
    }

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private RepoExplorerState RepoExplorerState => Store.GetState<RepoExplorerState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        RepositoryExplorerResult? repositoryExplorerResult = RepoExplorerState.RepositoryExplorerResult;
        if (repositoryExplorerResult?.RepositoryMap is not RepositoryMap repositoryMap)
        {
          return default;
        }

        NodeRouteMatch nodeRouteMatch = NodeRoute.Match(repositoryMap, action.SubPath);
        RepoExplorerState.RouteSubPath = action.SubPath;
        RepoExplorerState.RouteMessage = nodeRouteMatch.Message;
        RepoExplorerState.SelectedNodeKey = nodeRouteMatch.Key;
        if (nodeRouteMatch.RoutePath is RoutePath routePath)
        {
          RepoExplorerState.ExpandedNodes = RepoExplorerState.ExpandedNodes.Add(routePath.AreaKey);
          return default;
        }

        if (nodeRouteMatch.NodePath is not NodePath nodePath)
        {
          return default;
        }

        if (nodePath.SliceMap is SliceMap sliceMap)
        {
          RepoExplorerState.ExpandedNodes = RepoExplorerState.ExpandedNodes.Add(RepositoryTreeView.ProjectKey(nodePath.ProjectMap));
          if (nodePath.TypeMap is not null)
          {
            RepoExplorerState.ExpandedNodes = RepoExplorerState.ExpandedNodes.Add(RepositoryTreeView.SliceKey(nodePath.ProjectMap, sliceMap));
          }
        }

        if (RepoExplorerState.HideTests && TestProjectRule.Classify(nodePath.ProjectMap, repositoryExplorerResult.TestFrameworks).IsTestProject)
        {
          RepoExplorerState.HideTests = false;
        }

        return default;
      }
    }
  }
}
