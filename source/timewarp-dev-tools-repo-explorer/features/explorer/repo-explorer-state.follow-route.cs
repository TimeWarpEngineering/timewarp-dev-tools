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
// Hide tests off, else its row could not show; a generated-only type turns Hide generated off for
// the same reason (task 030). An unknown node keeps the tree as it is and clears
// the selection, so no row claims to be the pane on screen.
// Task 021: a route link selects the route (its RoutePath key) and adds its area to ExpandedNodes,
// so the route's row shows in the unfiltered tree's Routes group. Hide tests does not apply to it.
// Task 023: while a filter is set the tree reads FilterToggledNodes, not ExpandedNodes, so the
// node's area, or its project and slice, are also opened there (SetOpen) when the filter keeps them;
// the tree then scrolls the row into view. A node the filter hides keeps its pane and has no row.
// Task 027: the matrix URL shows the matrix and leaves SelectedNodeKey as it is, so the tree keeps
// the row the person came from. A label URL shows the label pane and clears the selection, as the
// overview does: a label is not a tree node, so no row claims to be the pane on screen. Every other
// URL turns both off.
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
        RepoExplorerState.MatrixShown = nodeRouteMatch.IsMatrix;
        RepoExplorerState.SelectedLabel = nodeRouteMatch.Label;
        if (nodeRouteMatch.IsMatrix)
        {
          return default;
        }

        RepoExplorerState.SelectedNodeKey = nodeRouteMatch.Key;
        if (nodeRouteMatch.RoutePath is RoutePath routePath)
        {
          RepoExplorerState.ExpandedNodes = RepoExplorerState.ExpandedNodes.Add(routePath.AreaKey);
          if (RepoExplorerState.Filtered && RouteTreeView.Of(repositoryMap, RepoExplorerState.Filter).Areas.FirstOrDefault(areaNode => areaNode.Key == routePath.AreaKey) is AreaNode filteredAreaNode)
          {
            RepoExplorerState.SetOpen(filteredAreaNode.Key, filteredAreaNode.AutoOpen, open: true);
          }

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

        if (RepoExplorerState.HideGenerated && nodePath.TypeMap is { GeneratedOnly: true })
        {
          RepoExplorerState.HideGenerated = false;
        }

        if (RepoExplorerState.Filtered && nodePath.SliceMap is SliceMap shownSliceMap)
        {
          OpenFilteredAncestors(repositoryMap, repositoryExplorerResult.TestFrameworks, nodePath.ProjectMap, nodePath.TypeMap is null ? null : shownSliceMap);
        }

        return default;
      }

      private void OpenFilteredAncestors(RepositoryMap repositoryMap, ImmutableDictionary<string, ImmutableArray<string>> testFrameworks, Map.ProjectMap projectMap, SliceMap? sliceMap)
      {
        RepositoryTreeView repositoryTreeView = RepositoryTreeView.Of(repositoryMap, testFrameworks, RepoExplorerState.Filter, RepoExplorerState.HideTests, RepoExplorerState.HideGenerated);
        string projectKey = RepositoryTreeView.ProjectKey(projectMap);
        if (repositoryTreeView.Projects.FirstOrDefault(projectNode => projectNode.Key == projectKey) is not ProjectNode filteredProjectNode)
        {
          return;
        }

        RepoExplorerState.SetOpen(filteredProjectNode.Key, filteredProjectNode.AutoOpen, open: true);
        if (sliceMap is null)
        {
          return;
        }

        string sliceKey = RepositoryTreeView.SliceKey(projectMap, sliceMap);
        if (filteredProjectNode.Slices.FirstOrDefault(sliceNode => sliceNode.Key == sliceKey) is SliceNode filteredSliceNode)
        {
          RepoExplorerState.SetOpen(filteredSliceNode.Key, filteredSliceNode.AutoOpen, open: true);
        }
      }
    }
  }
}
