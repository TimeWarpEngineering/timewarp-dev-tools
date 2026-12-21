#region Purpose
// A route as a node of the Repo Explorer: its area, its tree key, its deep link, and what its pane
// lists beside it (the other verbs on its template and the rest of its area).
#endregion

#region Design
// Task 021 (task 018 Option A T3). The map records do not change: a route is still a RouteMap, and
// RoutePath wraps one with what the tree and the pane read.
// Area: the first template segment after the api/ prefix the route rule reads ([ApiRoute("api/…")],
// task 003). A template with one segment, or with nothing after the prefix, is its own area. The
// prefix matches without case; it is a constant, because the route rule has no configured prefix.
// A template with no segment at all ("" or "/") is the area "/".
// Order: routes by template, then verb (ordinal), the order the overview's routes table used; the
// tree's areas follow from it (RouteTreeView).
// Key: route:{verb} {template}|{request anchor}. A verb and template can repeat (two contracts that
// declare the same endpoint); the request's anchor is unique per map, so the key is too. An area's
// key is routes|area:{area}; an area opens and closes in the tree but has no pane or URL.
// OtherVerbsOf: the routes on the same template, this one left out. RestOfAreaOf: the area's routes
// on other templates (those on this template are the other verbs).
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Map;

public sealed record RoutePath(RouteMap RouteMap)
{
  public const string TemplatePrefix = "api";

  public const string AnyVerb = "ANY";

  public string Area => AreaOf(RouteMap.Template);

  public string Key => RouteKey(RouteMap);

  public string AreaKey => AreaKeyOf(Area);

  public string SubPath => NodeRoute.RouteSubPath(RouteMap);

  public static string AreaOf(string template)
  {
    ArgumentNullException.ThrowIfNull(template);
    string[] segments = template.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    return segments switch
    {
      [] => "/",
      [string only] => only,
      [string first, string second, ..] => string.Equals(first, TemplatePrefix, StringComparison.OrdinalIgnoreCase) ? second : first,
    };
  }

  public static string VerbOf(RouteMap routeMap)
  {
    ArgumentNullException.ThrowIfNull(routeMap);
    return routeMap.Verb.Length == 0 ? AnyVerb : routeMap.Verb;
  }

  public static string Label(RouteMap routeMap)
  {
    ArgumentNullException.ThrowIfNull(routeMap);
    return VerbOf(routeMap) + " " + routeMap.Template;
  }

  public static string RouteKey(RouteMap routeMap)
  {
    ArgumentNullException.ThrowIfNull(routeMap);
    return "route:" + routeMap.Verb + " " + routeMap.Template + "|" + routeMap.RequestTypeMap.Anchor;
  }

  public static string AreaKeyOf(string area) => "routes|area:" + area;

  public static ImmutableArray<RouteMap> Ordered(RepositoryMap repositoryMap)
  {
    ArgumentNullException.ThrowIfNull(repositoryMap);
    return
    [
      .. repositoryMap.Routes
        .OrderBy(routeMap => routeMap.Template, StringComparer.Ordinal)
        .ThenBy(routeMap => routeMap.Verb, StringComparer.Ordinal),
    ];
  }

  public static RoutePath? Find(RepositoryMap? repositoryMap, string? key)
  {
    if (repositoryMap is null || string.IsNullOrEmpty(key) || !key.StartsWith("route:", StringComparison.Ordinal))
    {
      return null;
    }

    return repositoryMap.Routes.FirstOrDefault(routeMap => RouteKey(routeMap) == key) is RouteMap foundRouteMap ? new RoutePath(foundRouteMap) : null;
  }

  public static ImmutableArray<RouteMap> OtherVerbsOf(RepositoryMap repositoryMap, RouteMap routeMap)
  {
    ArgumentNullException.ThrowIfNull(routeMap);
    string key = RouteKey(routeMap);
    return [.. Ordered(repositoryMap).Where(otherRouteMap => otherRouteMap.Template == routeMap.Template && RouteKey(otherRouteMap) != key)];
  }

  public static ImmutableArray<RouteMap> RestOfAreaOf(RepositoryMap repositoryMap, RouteMap routeMap)
  {
    ArgumentNullException.ThrowIfNull(routeMap);
    string area = AreaOf(routeMap.Template);
    return [.. Ordered(repositoryMap).Where(otherRouteMap => otherRouteMap.Template != routeMap.Template && AreaOf(otherRouteMap.Template) == area)];
  }
}
