#region Purpose
// The map the page renders: projects, their slices and types, and the endpoint routes.
#endregion

#region Design
// Plain immutable records built once per load, so the page never touches Roslyn objects and the
// workspace can be disposed as soon as the map exists. Paths are relative to the repository root.
// The builder records TestProjectVerdict (task 051) from the same project the scan selected.
// Once the workspace is disposed, every view reads that verdict from ProjectMap.
// TypeMap.Anchor is the type's id, unique per map (the builder adds -2, -3 to a repeat): the tree's
// type key and a route's key read it. Since task 021 no element carries it as an id and no link
// targets it; a route is a node with its own pane (RoutePath).
// SliceRootMatched (task 026, D5 of task 018) is a fact the builder records, not a rule: true only
// when at least one of the project's types sits at or under SliceRoot (a slice that is not Outside).
// A project with no types, or no compilation, is not matched. The page flags the rest with a hint to
// set TimeWarpSliceRoot; their types stay in the Outside slices group.
// Declarations (task 030): a type records every place it is declared, handwritten ones first (by
// path, then line), then the ones in source-generated documents (by hint name, then line). A
// handwritten declaration's Path is relative to the repository root; a generated one's is the
// generator's hint name, its Header the file's first comment line after its auto-generated marker
// comment (or null), and its SourceKey the key of its text in RepositoryMap.GeneratedSources, kept here because
// the workspace is gone once the map exists and a generated document has no file in the repository.
// Location is the first declaration's path:line, so a type with a handwritten part keeps the
// location it had before task 030. GeneratedOnly is a type with no handwritten declaration; the
// counts below say how many there are, so the page can print them and Hide generated can drop them.
// RouteSlug (task 030, review M1) is null for every type whose link is the slug of its full name;
// the builder sets it on a type whose slug an earlier type already answers, so
// that type gets a link of its own (NodeRoute.TypeSlug).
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
  public ImmutableDictionary<string, string> GeneratedSources { get; init; } = ImmutableDictionary<string, string>.Empty;

  public IEnumerable<RouteMap> Routes => Projects.SelectMany(projectMap => projectMap.Routes);

  public int TypeCount => Projects.Sum(projectMap => projectMap.TypeCount);

  public int GeneratedOnlyTypeCount => Projects.Sum(projectMap => projectMap.GeneratedOnlyTypeCount);

  public int UnmatchedSliceRootProjectCount => Projects.Count(projectMap => !projectMap.SliceRootMatched);
}

public sealed record ProjectMap
(
  string Name,
  string RelativePath,
  string SliceRoot,
  bool SliceRootMatched,
  ImmutableArray<SliceMap> Slices,
  ImmutableArray<RouteMap> Routes,
  TestProjectVerdict TestProjectVerdict
)
{
  public int TypeCount => Slices.Sum(sliceMap => sliceMap.Types.Length);

  public int GeneratedOnlyTypeCount => Slices.Sum(sliceMap => sliceMap.GeneratedOnlyTypeCount);
}

public sealed record SliceMap(string Id, SliceTier SliceTier, ImmutableArray<TypeMap> Types)
{
  public int GeneratedOnlyTypeCount => Types.Count(typeMap => typeMap.GeneratedOnly);

  public string Label => SliceTier switch
  {
    SliceTier.Outside => "Outside slices",
    SliceTier.Substrate => "Substrate",
    _ => Id,
  };
}

public sealed record TypeMap(string FullName, string Name, string Kind, ImmutableArray<TypeDeclaration> Declarations, string Anchor)
{
  public string? RouteSlug { get; init; }

  public string Location => Declarations.IsDefaultOrEmpty ? "" : Declarations[0].Location;

  public bool GeneratedOnly => !Declarations.IsDefaultOrEmpty && Declarations.All(typeDeclaration => typeDeclaration.Generated);
}

public sealed record TypeDeclaration(string Path, int Line, bool Generated, string? Header = null, string? SourceKey = null)
{
  public string Location => Path + ":" + Line.ToString(CultureInfo.InvariantCulture);
}

public sealed record RouteMap(string Verb, string Template, TypeMap RequestTypeMap, TypeMap? HandlerTypeMap);
