#region Purpose
// Which Repo Explorer type page a drawn element, or a model's file, opens: the domain-neutral rule
// that turns a name into exactly one mapped type, and the link to that type's pane.
#endregion

#region Design
// Task 028. The rule reads only the Repo Explorer's RepositoryMap and the element's name; it knows no
// diagram kind and no domain (RFC task 017). A type's simple name is TypeMap.Name after its last dot
// (a nested type's containing types go) with its type parameters dropped (Box<T> is Box); an element
// matches a type whose simple name equals the element's name, ordinally.
// The candidates are narrowed in three tiers, and the first tier that holds any candidate decides:
//   1. a type with a handwritten declaration in the model file's folder,
//   2. a type of the model file's project (the project whose folder holds the file, deepest first),
//   3. any type in the repository.
// One candidate in that tier is the type; two or more is no type, so the page never guesses between
// namesakes, even when a lower tier would hold one. A model with no file (a solution diagram) skips
// tiers 1 and 2.
// ForFile is the source pane's heading: the type declared first (by line) by a handwritten
// declaration in that file, or none. Every type in the file is in that file, so taking the first is
// not a guess between candidates.
// IsSameRepository guards both: the map must be of the repository the catalog draws (full roots,
// ordinal on Linux and ignoring case elsewhere), or no link is offered.
// Href is built from NodeRoute.TypeSubPath under the Repo Explorer plugin's id, the link the Repo
// Explorer itself puts in the address bar for that type.
#endregion

namespace TimeWarp.DevTools.Diagrams.Catalog;

public static class DiagramTypeLink
{
  private static StringComparer RootStringComparer { get; } = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;

  public static bool IsSameRepository(RepositoryMap? repositoryMap, DiagramCatalog? diagramCatalog) =>
    repositoryMap is not null
    && diagramCatalog is not null
    && RootStringComparer.Equals(Path.TrimEndingDirectorySeparator(repositoryMap.RepositoryRoot), Path.TrimEndingDirectorySeparator(diagramCatalog.RepositoryRoot));

  public static string Href(TypeMap typeMap)
  {
    ArgumentNullException.ThrowIfNull(typeMap);
    return "/" + RepoExplorerPlugin.PluginId + "/" + NodeRoute.TypeSubPath(typeMap);
  }

  public static string SimpleName(string typeName)
  {
    ArgumentNullException.ThrowIfNull(typeName);
    int genericStart = typeName.IndexOf('<', StringComparison.Ordinal);
    string withoutParameters = genericStart < 0 ? typeName : typeName[..genericStart];
    int lastDot = withoutParameters.LastIndexOf('.');
    return lastDot < 0 ? withoutParameters : withoutParameters[(lastDot + 1)..];
  }

  public static TypeMap? ForElement(RepositoryMap repositoryMap, string? modelRelativePath, string elementName)
  {
    ArgumentNullException.ThrowIfNull(repositoryMap);
    ArgumentNullException.ThrowIfNull(elementName);
    (ProjectMap ProjectMap, TypeMap TypeMap)[] candidates =
    [
      .. repositoryMap.Projects
        .SelectMany(projectMap => projectMap.Slices.SelectMany(sliceMap => sliceMap.Types).Select(typeMap => (projectMap, typeMap)))
        .Where(candidate => string.Equals(SimpleName(candidate.typeMap.Name), elementName, StringComparison.Ordinal)),
    ];
    if (candidates.Length == 0)
    {
      return null;
    }

    string modelPath = Normalize(modelRelativePath);
    if (modelPath.Length > 0)
    {
      string folder = FolderOf(modelPath);
      (ProjectMap ProjectMap, TypeMap TypeMap)[] sameFolder =
      [
        .. candidates.Where(candidate => candidate.TypeMap.Declarations.Any(typeDeclaration => !typeDeclaration.Generated && FolderOf(Normalize(typeDeclaration.Path)) == folder)),
      ];
      if (sameFolder.Length > 0)
      {
        return Single(sameFolder);
      }

      if (ProjectOf(repositoryMap, modelPath) is ProjectMap modelProjectMap)
      {
        (ProjectMap ProjectMap, TypeMap TypeMap)[] sameProject = [.. candidates.Where(candidate => ReferenceEquals(candidate.ProjectMap, modelProjectMap))];
        if (sameProject.Length > 0)
        {
          return Single(sameProject);
        }
      }
    }

    return Single(candidates);
  }

  public static TypeMap? ForFile(RepositoryMap repositoryMap, string? relativePath)
  {
    ArgumentNullException.ThrowIfNull(repositoryMap);
    string path = Normalize(relativePath);
    if (path.Length == 0)
    {
      return null;
    }

    return repositoryMap.Projects
      .SelectMany(projectMap => projectMap.Slices.SelectMany(sliceMap => sliceMap.Types))
      .Select(typeMap => (TypeMap: typeMap, Line: typeMap.Declarations.Where(typeDeclaration => !typeDeclaration.Generated && Normalize(typeDeclaration.Path) == path).Select(typeDeclaration => (int?)typeDeclaration.Line).Min()))
      .Where(item => item.Line is not null)
      .OrderBy(item => item.Line)
      .ThenBy(item => item.TypeMap.FullName, StringComparer.Ordinal)
      .Select(item => item.TypeMap)
      .FirstOrDefault();
  }

  private static TypeMap? Single((ProjectMap ProjectMap, TypeMap TypeMap)[] candidates) =>
    candidates.Length == 1 ? candidates[0].TypeMap : null;

  private static ProjectMap? ProjectOf(RepositoryMap repositoryMap, string modelPath) =>
    repositoryMap.Projects
      .Select(projectMap => (ProjectMap: projectMap, Folder: FolderOf(Normalize(projectMap.RelativePath))))
      .Where(item => item.Folder.Length == 0 || modelPath.StartsWith(item.Folder + "/", StringComparison.Ordinal))
      .OrderByDescending(item => item.Folder.Length)
      .Select(item => item.ProjectMap)
      .FirstOrDefault();

  private static string Normalize(string? path) => (path ?? "").Replace('\\', '/').TrimStart('/');

  private static string FolderOf(string path)
  {
    int lastSlash = path.LastIndexOf('/');
    return lastSlash < 0 ? "" : path[..lastSlash];
  }
}
