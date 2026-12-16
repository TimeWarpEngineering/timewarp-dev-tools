#region Purpose
// The Repo Explorer's deep links: the sub-path of each tree node under /repo-explorer, the slug rule
// its segments follow, and the match of a sub-path back to a node of the map.
#endregion

#region Design
// Task 020 (task 018 Option A T2, D2). Three node routes under the plugin's sub-path:
//   projects/{project}                   a project, by the slug of its name
//   projects/{project}/slices/{slice}    a slice of that project, by the slug of its label
//   types/{type}                         a type, by the slug of its full name
// The empty sub-path is the overview. The shell routes a plugin with {*SubPath:nonfile}, which
// refuses a last segment with a dot, and a type's full name has dots, so every segment is a slug.
// Slug: lowercase (invariant), then each of . ` + < > / and each whitespace character becomes -,
// then each run of - becomes one -. Slug is idempotent, so a sub-path segment is matched by the slug
// of the segment (after URL unescape) against the slug of each candidate: an upper-case or escaped
// link still finds its node. Matching walks the map in RepositoryMap order and takes the first
// node whose slug matches, so two names that differ only in characters the rule folds (Foo.Bar and
// Foo+Bar) share a URL and it opens the first one; the round-trip test covers every node of a map
// that has no such pair.
// The repository is never in the URL (D2): a link carries the node only and resolves against the
// map the host holds now. A sub-path that matches no route shape, or names a node the map does not
// have, is a NodeRouteMatch with a Message the pane shows; nothing throws.
// NodePath carries a node with its ancestors, so the pane can print breadcrumbs and the tree can be
// opened down to it. Its Key is the tree's key (RepositoryTreeView.ProjectKey, SliceKey, TypeKey).
// NodePath.DiagnosticsOf: the workspace diagnostics are plain messages, so a project owns the ones
// whose text names its project file, by absolute path or by its path relative to the repository
// root; a message that names no project file belongs to the repository only. NodePath.RoutesOf: the
// routes that name a type as their request or their handler, in the overview's order.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Map;

public static class NodeRoute
{
  public const string ProjectsSegment = "projects";

  public const string SlicesSegment = "slices";

  public const string TypesSegment = "types";

  private const string FoldedCharacters = ".`+<>/";

  public static string Slug(string text)
  {
    ArgumentNullException.ThrowIfNull(text);
    StringBuilder stringBuilder = new(text.Length);
    foreach (char character in text.ToLowerInvariant())
    {
      char slugCharacter = FoldedCharacters.Contains(character, StringComparison.Ordinal) || char.IsWhiteSpace(character) ? '-' : character;
      if (slugCharacter == '-' && stringBuilder.Length > 0 && stringBuilder[^1] == '-')
      {
        continue;
      }

      stringBuilder.Append(slugCharacter);
    }

    return stringBuilder.ToString();
  }

  public static string ProjectSubPath(ProjectMap projectMap)
  {
    ArgumentNullException.ThrowIfNull(projectMap);
    return ProjectsSegment + "/" + Slug(projectMap.Name);
  }

  public static string SliceSubPath(ProjectMap projectMap, SliceMap sliceMap)
  {
    ArgumentNullException.ThrowIfNull(sliceMap);
    return ProjectSubPath(projectMap) + "/" + SlicesSegment + "/" + Slug(sliceMap.Label);
  }

  public static string TypeSubPath(TypeMap typeMap)
  {
    ArgumentNullException.ThrowIfNull(typeMap);
    return TypesSegment + "/" + Slug(typeMap.FullName);
  }

  public static NodeRouteMatch Match(RepositoryMap repositoryMap, string? subPath)
  {
    ArgumentNullException.ThrowIfNull(repositoryMap);
    string trimmedSubPath = (subPath ?? "").Trim('/');
    string[] segments = [.. trimmedSubPath.Split('/', StringSplitOptions.RemoveEmptyEntries).Select(segment => Slug(Uri.UnescapeDataString(segment)))];
    return segments switch
    {
      [] => new NodeRouteMatch(trimmedSubPath, null, null),
      [ProjectsSegment, string projectSlug] => MatchProject(repositoryMap, trimmedSubPath, projectSlug),
      [ProjectsSegment, string projectSlug, SlicesSegment, string sliceSlug] => MatchSlice(repositoryMap, trimmedSubPath, projectSlug, sliceSlug),
      [TypesSegment, string typeSlug] => MatchType(repositoryMap, trimmedSubPath, typeSlug),
      _ => new NodeRouteMatch(trimmedSubPath, null, $"The Repo Explorer has no page at “{trimmedSubPath}”."),
    };
  }

  private static NodeRouteMatch MatchProject(RepositoryMap repositoryMap, string subPath, string projectSlug) =>
    FindProject(repositoryMap, projectSlug) is ProjectMap projectMap
      ? new NodeRouteMatch(subPath, new NodePath(projectMap, null, null), null)
      : new NodeRouteMatch(subPath, null, $"No project “{projectSlug}” in this repository.");

  private static NodeRouteMatch MatchSlice(RepositoryMap repositoryMap, string subPath, string projectSlug, string sliceSlug)
  {
    if (FindProject(repositoryMap, projectSlug) is not ProjectMap projectMap)
    {
      return new NodeRouteMatch(subPath, null, $"No project “{projectSlug}” in this repository.");
    }

    return projectMap.Slices.FirstOrDefault(sliceMap => Slug(sliceMap.Label) == sliceSlug) is SliceMap sliceMap
      ? new NodeRouteMatch(subPath, new NodePath(projectMap, sliceMap, null), null)
      : new NodeRouteMatch(subPath, null, $"No slice “{sliceSlug}” in project {projectMap.Name}.");
  }

  private static NodeRouteMatch MatchType(RepositoryMap repositoryMap, string subPath, string typeSlug)
  {
    foreach (ProjectMap projectMap in repositoryMap.Projects)
    {
      foreach (SliceMap sliceMap in projectMap.Slices)
      {
        if (sliceMap.Types.FirstOrDefault(typeMap => Slug(typeMap.FullName) == typeSlug) is TypeMap typeMap)
        {
          return new NodeRouteMatch(subPath, new NodePath(projectMap, sliceMap, typeMap), null);
        }
      }
    }

    return new NodeRouteMatch(subPath, null, $"No type “{typeSlug}” in this repository.");
  }

  private static ProjectMap? FindProject(RepositoryMap repositoryMap, string projectSlug) =>
    repositoryMap.Projects.FirstOrDefault(projectMap => Slug(projectMap.Name) == projectSlug);
}

public sealed record NodeRouteMatch(string SubPath, NodePath? NodePath, string? Message)
{
  public bool IsOverview => NodePath is null && Message is null;
}

public sealed record NodePath(ProjectMap ProjectMap, SliceMap? SliceMap, TypeMap? TypeMap)
{
  public string Key =>
    TypeMap is not null ? RepositoryTreeView.TypeKey(TypeMap)
    : SliceMap is not null ? RepositoryTreeView.SliceKey(ProjectMap, SliceMap)
    : RepositoryTreeView.ProjectKey(ProjectMap);

  public string SubPath =>
    TypeMap is not null ? NodeRoute.TypeSubPath(TypeMap)
    : SliceMap is not null ? NodeRoute.SliceSubPath(ProjectMap, SliceMap)
    : NodeRoute.ProjectSubPath(ProjectMap);

  public static NodePath? Find(RepositoryMap? repositoryMap, string? key)
  {
    if (repositoryMap is null || string.IsNullOrEmpty(key))
    {
      return null;
    }

    foreach (ProjectMap projectMap in repositoryMap.Projects)
    {
      if (RepositoryTreeView.ProjectKey(projectMap) == key)
      {
        return new NodePath(projectMap, null, null);
      }

      foreach (SliceMap sliceMap in projectMap.Slices)
      {
        if (RepositoryTreeView.SliceKey(projectMap, sliceMap) == key)
        {
          return new NodePath(projectMap, sliceMap, null);
        }

        if (sliceMap.Types.FirstOrDefault(typeMap => RepositoryTreeView.TypeKey(typeMap) == key) is TypeMap typeMap)
        {
          return new NodePath(projectMap, sliceMap, typeMap);
        }
      }
    }

    return null;
  }

  public static ImmutableArray<string> DiagnosticsOf(RepositoryMap repositoryMap, ProjectMap projectMap)
  {
    ArgumentNullException.ThrowIfNull(repositoryMap);
    ArgumentNullException.ThrowIfNull(projectMap);
    string absolutePath = Path.Combine(repositoryMap.RepositoryRoot, projectMap.RelativePath);
    return
    [
      .. repositoryMap.Diagnostics.Where
      (
        diagnostic => diagnostic.Contains(absolutePath, StringComparison.Ordinal) || diagnostic.Contains(projectMap.RelativePath, StringComparison.Ordinal)
      ),
    ];
  }

  public static ImmutableArray<RouteMap> RoutesOf(RepositoryMap repositoryMap, TypeMap typeMap)
  {
    ArgumentNullException.ThrowIfNull(repositoryMap);
    ArgumentNullException.ThrowIfNull(typeMap);
    return
    [
      .. repositoryMap.Routes
        .Where(routeMap => routeMap.RequestTypeMap.Anchor == typeMap.Anchor || routeMap.HandlerTypeMap?.Anchor == typeMap.Anchor)
        .OrderBy(routeMap => routeMap.Template, StringComparer.Ordinal)
        .ThenBy(routeMap => routeMap.Verb, StringComparer.Ordinal),
    ];
  }
}
