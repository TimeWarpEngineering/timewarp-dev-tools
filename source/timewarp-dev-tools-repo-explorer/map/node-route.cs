#region Purpose
// The Repo Explorer's deep links: the sub-path of each tree node under /repo-explorer, the slug rule
// its segments follow, and the match of a sub-path back to a node of the map.
#endregion

#region Design
// Only these nested cases can construct a match. SubPath preserves the URL spelling
// so an escaped or mixed-case link is followed just once. A tree click shows its pane
// immediately with no applied SubPath. When navigation lands, FollowRoute must still
// open the ancestors in the unfiltered tree.
// Task 020 (task 018 Option A T2, D2). Three node routes under the plugin's sub-path:
//   projects/{project}                   a project, by the slug of its name
//   projects/{project}/slices/{slice}    a slice of that project, by the slug of its label
//   types/{type}                         a type, by the slug of its full name
// Task 021 (T3) adds the fourth:
//   routes/{verb}/{template}             a route, by its verb lowercased and TemplateSlug of its
//                                        template (RoutePath)
// The empty sub-path is the overview. The shell routes a plugin with {*SubPath:nonfile}, which
// refuses a last segment with a dot, and a type's full name has dots, so every segment is a slug.
// Slug: lowercase (invariant), then each of . ` + < > / and each whitespace character becomes -,
// then each run of - becomes one -. Slug is idempotent, so a sub-path segment is matched by the slug
// of the segment (after URL unescape) against the slug of each candidate: an upper-case or escaped
// link still finds its node. Matching walks the map in RepositoryMap order and takes the first
// node whose slug matches. TypeSlug uses the builder's RouteSlug when present, otherwise the
// slug of the full name. The first handwritten type keeps the bare slug. Later handwritten
// namesakes get numeric suffixes and generated-only namesakes get -generated, -generated-2, ...
// The repository is never in the URL (D2): a link carries the node only and resolves against the
// map the host holds now. A sub-path that matches no route shape, or names a node the map does not
// have, is a NodeRouteMatch.Unknown with a Message the pane shows; nothing throws. NodeRouteMatch.Key is the
// tree key of the node or route it names.
// TemplateSlug is stricter than Slug: a template carries { } ? : * = and a path segment must not (?
// starts the query). Lowercase, then every character that is not an ASCII letter, digit, - or _
// becomes -, runs of - collapse, and - is trimmed at both ends ("-" when nothing is left). It is
// idempotent, so Match joins the segments after the verb with / and slugs them: routes/post/api/x
// (slashes kept) finds the route routes/post/api-x names. The verb segment is the verb lowercased,
// "any" for a route whose attribute names no verb. Two templates that slug alike under one verb
// share a URL and it opens the first in RoutePath.Ordered.
// NodePath carries a node with its ancestors, so the pane can print breadcrumbs and the tree can be
// opened down to it. Its Key is the tree's key (RepositoryTreeView.ProjectKey, SliceKey, TypeKey).
// Task 027 (T9) adds two views that are not tree nodes:
//   matrix                               the Features by projects matrix (FeatureMatrix)
//   labels/{label}                       a slice label across projects, by the slug of the label
// A matrix match is Matrix with no key, so FollowRoute keeps the tree's selection under it. A
// label match carries the label as the map prints it (FeatureMatrix.FindLabel, first in map order).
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

  public const string RoutesSegment = "routes";

  public const string MatrixSegment = "matrix";

  public const string LabelsSegment = "labels";

  private const string FoldedCharacters = ".`+<>/";

  public static string Link(string basePath, string subPath) =>
    subPath.Length == 0 ? basePath : basePath.TrimEnd('/') + "/" + subPath;

  internal static bool IsSitePath(string href) =>
    href.StartsWith('/') && !href.StartsWith("//", StringComparison.Ordinal) && !href.Contains('\\', StringComparison.Ordinal);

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

  public static string TemplateSlug(string template)
  {
    ArgumentNullException.ThrowIfNull(template);
    StringBuilder stringBuilder = new(template.Length);
    foreach (char character in template.ToLowerInvariant())
    {
      char slugCharacter = char.IsAsciiLetterOrDigit(character) || character is '-' or '_' ? character : '-';
      if (slugCharacter == '-' && (stringBuilder.Length == 0 || stringBuilder[^1] == '-'))
      {
        continue;
      }

      stringBuilder.Append(slugCharacter);
    }

    string slug = stringBuilder.ToString().TrimEnd('-');
    return slug.Length == 0 ? "-" : slug;
  }

  public static string VerbSegment(string verb)
  {
    ArgumentNullException.ThrowIfNull(verb);
    return verb.Length == 0 ? "any" : Slug(verb);
  }

  public static string RouteSubPath(RouteMap routeMap)
  {
    ArgumentNullException.ThrowIfNull(routeMap);
    return RoutesSegment + "/" + VerbSegment(routeMap.Verb) + "/" + TemplateSlug(routeMap.Template);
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

  public static string LabelSubPath(string label)
  {
    ArgumentNullException.ThrowIfNull(label);
    return LabelsSegment + "/" + Slug(label);
  }

  public static string TypeSlug(TypeMap typeMap)
  {
    ArgumentNullException.ThrowIfNull(typeMap);
    return typeMap.RouteSlug ?? Slug(typeMap.FullName);
  }

  public static string TypeSubPath(TypeMap typeMap) => TypesSegment + "/" + TypeSlug(typeMap);

  public static NodeRouteMatch Match(RepositoryMap repositoryMap, string? subPath)
  {
    ArgumentNullException.ThrowIfNull(repositoryMap);
    string trimmedSubPath = (subPath ?? "").Trim('/');
    string[] rawSegments = [.. trimmedSubPath.Split('/', StringSplitOptions.RemoveEmptyEntries).Select(Uri.UnescapeDataString)];
    string[] segments = [.. rawSegments.Select(Slug)];
    return segments switch
    {
      [] => new NodeRouteMatch.Overview(trimmedSubPath),
      [ProjectsSegment, string projectSlug] => MatchProject(repositoryMap, trimmedSubPath, projectSlug),
      [ProjectsSegment, string projectSlug, SlicesSegment, string sliceSlug] => MatchSlice(repositoryMap, trimmedSubPath, projectSlug, sliceSlug),
      [TypesSegment, string typeSlug] => MatchType(repositoryMap, trimmedSubPath, typeSlug),
      [MatrixSegment] => new NodeRouteMatch.Matrix(trimmedSubPath),
      [LabelsSegment, string labelSlug] => MatchLabel(repositoryMap, trimmedSubPath, labelSlug),
      [RoutesSegment, string verbSlug, _, ..] => MatchRoute(repositoryMap, trimmedSubPath, verbSlug, TemplateSlug(string.Join('/', rawSegments[2..]))),
      _ => new NodeRouteMatch.Unknown(trimmedSubPath, $"The Repo Explorer has no page at “{trimmedSubPath}”."),
    };
  }

  private static NodeRouteMatch MatchProject(RepositoryMap repositoryMap, string subPath, string projectSlug) =>
    FindProject(repositoryMap, projectSlug) is ProjectMap projectMap
      ? new NodeRouteMatch.Node(subPath, new NodePath(projectMap, null, null))
      : new NodeRouteMatch.Unknown(subPath, $"No project “{projectSlug}” in this repository.");

  private static NodeRouteMatch MatchSlice(RepositoryMap repositoryMap, string subPath, string projectSlug, string sliceSlug)
  {
    if (FindProject(repositoryMap, projectSlug) is not ProjectMap projectMap)
    {
      return new NodeRouteMatch.Unknown(subPath, $"No project “{projectSlug}” in this repository.");
    }

    return projectMap.Slices.FirstOrDefault(sliceMap => Slug(sliceMap.Label) == sliceSlug) is SliceMap sliceMap
      ? new NodeRouteMatch.Node(subPath, new NodePath(projectMap, sliceMap, null))
      : new NodeRouteMatch.Unknown(subPath, $"No slice “{sliceSlug}” in project {projectMap.Name}.");
  }

  private static NodeRouteMatch MatchType(RepositoryMap repositoryMap, string subPath, string typeSlug)
  {
    foreach (ProjectMap projectMap in repositoryMap.Projects)
    {
      foreach (SliceMap sliceMap in projectMap.Slices)
      {
        if (sliceMap.Types.FirstOrDefault(typeMap => TypeSlug(typeMap) == typeSlug) is TypeMap typeMap)
        {
          return new NodeRouteMatch.Node(subPath, new NodePath(projectMap, sliceMap, typeMap));
        }
      }
    }

    return new NodeRouteMatch.Unknown(subPath, $"No type “{typeSlug}” in this repository.");
  }

  private static NodeRouteMatch MatchRoute(RepositoryMap repositoryMap, string subPath, string verbSlug, string templateSlug) =>
    RoutePath.Ordered(repositoryMap).FirstOrDefault(routeMap => VerbSegment(routeMap.Verb) == verbSlug && TemplateSlug(routeMap.Template) == templateSlug) is RouteMap routeMap
      ? new NodeRouteMatch.Route(subPath, new RoutePath(routeMap))
      : new NodeRouteMatch.Unknown(subPath, $"No {verbSlug.ToUpperInvariant()} route “{templateSlug}” in this repository.");

  private static NodeRouteMatch MatchLabel(RepositoryMap repositoryMap, string subPath, string labelSlug) =>
    FeatureMatrix.FindLabel(repositoryMap, labelSlug) is string label
      ? new NodeRouteMatch.Label(subPath, label)
      : new NodeRouteMatch.Unknown(subPath, $"No slice label “{labelSlug}” in this repository.");

  private static ProjectMap? FindProject(RepositoryMap repositoryMap, string projectSlug) =>
    repositoryMap.Projects.FirstOrDefault(projectMap => Slug(projectMap.Name) == projectSlug);
}

public abstract class NodeRouteMatch
{
  private NodeRouteMatch(string? subPath) => SubPath = subPath;

  public string? SubPath { get; }

  public virtual string? Key => null;

  public sealed class Overview(string subPath) : NodeRouteMatch(subPath);

  public sealed class Unknown(string subPath, string message) : NodeRouteMatch(subPath)
  {
    public string Message { get; } = message;
  }

  public sealed class Matrix(string subPath) : NodeRouteMatch(subPath);

  public sealed class Label(string subPath, string name) : NodeRouteMatch(subPath)
  {
    public string Name { get; } = name;
  }

  public sealed class Node(string? subPath, NodePath nodePath) : NodeRouteMatch(subPath)
  {
    public NodePath NodePath { get; } = nodePath;

    public override string Key => NodePath.Key;
  }

  public sealed class Route(string? subPath, RoutePath routePath) : NodeRouteMatch(subPath)
  {
    public RoutePath RoutePath { get; } = routePath;

    public override string Key => RoutePath.Key;
  }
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
