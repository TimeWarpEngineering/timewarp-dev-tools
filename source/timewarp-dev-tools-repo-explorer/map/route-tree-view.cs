#region Purpose
// What the Repo Explorer sidebar's Routes group shows of a map: its areas, each with the routes the
// filter keeps, the counts the tree prints, and which routes have no handler.
#endregion

#region Design
// Task 021. Pure, built each render from the map and the filter, like RepositoryTreeView. Areas are
// RoutePath.AreaOf each template, in the order of their first route in RoutePath.Ordered, which is
// template order; routes keep that order inside an area.
// The filter ignores case. An area whose name matches keeps all its routes; otherwise a route stays
// when its verb and template, its request's short name or its handler's short name match, and an
// area stays when any of its routes does. AutoOpen marks an area holding a match of its own, so the
// tree opens it while the filter is set (RepoExplorerState.IsOpen), the way a slice opens.
// Hide tests does not apply: a route's request and handler live in non-test projects in practice,
// and the group never hides a route without saying so.
// TotalRouteCount is every route of the map; the group is absent when it is zero.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Map;

public sealed record RouteTreeView(ImmutableArray<AreaNode> Areas, int TotalRouteCount, bool Filtered)
{
  public int ShownRouteCount => Areas.Sum(areaNode => areaNode.Routes.Length);

  public static RouteTreeView Of(RepositoryMap repositoryMap, string? filter)
  {
    ArgumentNullException.ThrowIfNull(repositoryMap);
    string trimmedFilter = (filter ?? "").Trim();
    ImmutableArray<RouteMap> routeMaps = RoutePath.Ordered(repositoryMap);
    ImmutableArray<AreaNode>.Builder areasBuilder = ImmutableArray.CreateBuilder<AreaNode>();
    foreach (IGrouping<string, RouteMap> areaGrouping in routeMaps.GroupBy(routeMap => RoutePath.AreaOf(routeMap.Template), StringComparer.Ordinal))
    {
      bool areaMatches = trimmedFilter.Length == 0 || Contains(areaGrouping.Key, trimmedFilter);
      ImmutableArray<RouteNode> routeNodes =
      [
        .. areaGrouping
          .Where(routeMap => areaMatches || Matches(routeMap, trimmedFilter))
          .Select(routeMap => new RouteNode(RoutePath.RouteKey(routeMap), routeMap)),
      ];
      if (routeNodes.IsEmpty)
      {
        continue;
      }

      bool autoOpen = trimmedFilter.Length > 0 && areaGrouping.Any(routeMap => Matches(routeMap, trimmedFilter));
      areasBuilder.Add(new AreaNode(RoutePath.AreaKeyOf(areaGrouping.Key), areaGrouping.Key, routeNodes, autoOpen));
    }

    return new RouteTreeView(areasBuilder.ToImmutable(), routeMaps.Length, trimmedFilter.Length > 0);
  }

  private static bool Matches(RouteMap routeMap, string filter) =>
    Contains(RoutePath.Label(routeMap), filter)
    || Contains(routeMap.RequestTypeMap.Name, filter)
    || (routeMap.HandlerTypeMap is TypeMap handlerTypeMap && Contains(handlerTypeMap.Name, filter));

  private static bool Contains(string text, string filter) => text.Contains(filter, StringComparison.OrdinalIgnoreCase);
}

public sealed record AreaNode(string Key, string Area, ImmutableArray<RouteNode> Routes, bool AutoOpen)
{
  public int MissingHandlerCount => Routes.Count(routeNode => routeNode.RouteMap.HandlerTypeMap is null);
}

public sealed record RouteNode(string Key, RouteMap RouteMap);
