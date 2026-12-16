#region Purpose
// The map the page renders: projects, their slices and types, and the endpoint routes.
#endregion

#region Design
// Plain immutable records built once per load, so the page never touches Roslyn objects and the
// workspace can be disposed as soon as the map exists. Paths are relative to the repository root.
// TypeMap.Anchor is the type's id, unique per map (the builder adds -2, -3 to a repeat): the tree's
// type key and a route's key read it. Since task 021 no element carries it as an id and no link
// targets it; a route is a node with its own pane (RoutePath).
// SliceRootMatched (task 026, D5 of task 018) is a fact the builder records, not a rule: true only
// when at least one of the project's types sits at or under SliceRoot (a slice that is not Outside).
// A project with no types, or no compilation, is not matched. The page flags the rest with a hint to
// set TimeWarpSliceRoot; their types stay in the Outside slices group.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Map;

public sealed record RepositoryMap
(
  string RepositoryRoot,
  string Source,
  TimeSpan LoadTime,
  ImmutableArray<ProjectMap> Projects,
  ImmutableArray<string> Diagnostics
)
{
  public IEnumerable<RouteMap> Routes => Projects.SelectMany(projectMap => projectMap.Routes);

  public int TypeCount => Projects.Sum(projectMap => projectMap.TypeCount);

  public int UnmatchedSliceRootProjectCount => Projects.Count(projectMap => !projectMap.SliceRootMatched);
}

public sealed record ProjectMap
(
  string Name,
  string RelativePath,
  string SliceRoot,
  bool SliceRootMatched,
  ImmutableArray<SliceMap> Slices,
  ImmutableArray<RouteMap> Routes
)
{
  public int TypeCount => Slices.Sum(sliceMap => sliceMap.Types.Length);
}

public sealed record SliceMap(string Id, SliceTier SliceTier, ImmutableArray<TypeMap> Types)
{
  public string Label => SliceTier switch
  {
    SliceTier.Outside => "Outside slices",
    SliceTier.Substrate => "Substrate",
    _ => Id,
  };
}

public sealed record TypeMap(string FullName, string Name, string Kind, string Location, string Anchor);

public sealed record RouteMap(string Verb, string Template, TypeMap RequestTypeMap, TypeMap? HandlerTypeMap);
