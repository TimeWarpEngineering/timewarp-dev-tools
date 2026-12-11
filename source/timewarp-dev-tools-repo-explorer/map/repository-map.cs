#region Purpose
// The map the page renders: projects, their slices and types, and the endpoint routes.
#endregion

#region Design
// Plain immutable records built once per load, so the page never touches Roslyn objects and the
// workspace can be disposed as soon as the map exists. Paths are relative to the repository root.
// TypeMap.Anchor is the element id the type's entry carries; a route's handler link targets it.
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
}

public sealed record ProjectMap
(
  string Name,
  string RelativePath,
  string SliceRoot,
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
