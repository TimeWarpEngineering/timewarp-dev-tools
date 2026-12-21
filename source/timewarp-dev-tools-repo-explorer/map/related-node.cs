#region Purpose
// Which node the Repo Explorer asks related-link contributors about: the type or slice on screen,
// named the way IRelatedLinkContributor reads it.
#endregion

#region Design
// Task 029. Only a type pane and a slice pane ask (the overview, a project, a route, a label and the
// matrix do not), so RequestFor returns null for every other selection. A type is its full name and
// DeclaringFile: the path of its first handwritten declaration, or of its first declaration when
// it has none (a generated-only type's hint name). Its namesakes in other projects have other files,
// so the pair names one type. A contributor that resolves names to types (Diagrams) compares the
// type it found with the same DeclaringFile. A slice is its Folders: the folders of its types'
// handwritten declarations. A slice is a namespace (SliceRule: folders do not decide a slice), so
// its folders are where its handwritten code is; a slice with only generated code has none.
// Paths are relative to the repository root with forward slashes, as TypeDeclaration.Path is.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Map;

public static class RelatedNode
{
  public static RelatedLinkRequest? RequestFor(RepositoryMap? repositoryMap, NodePath? nodePath)
  {
    if (repositoryMap is null || nodePath is null)
    {
      return null;
    }

    if (nodePath.TypeMap is TypeMap typeMap)
    {
      return RelatedLinkRequest.ForType(repositoryMap.RepositoryRoot, typeMap.FullName, DeclaringFile(typeMap));
    }

    return nodePath.SliceMap is SliceMap sliceMap
      ? RelatedLinkRequest.ForFolders(repositoryMap.RepositoryRoot, Folders(sliceMap))
      : null;
  }

  public static string? DeclaringFile(TypeMap typeMap)
  {
    ArgumentNullException.ThrowIfNull(typeMap);
    if (typeMap.Declarations.IsDefaultOrEmpty)
    {
      return null;
    }

    TypeDeclaration typeDeclaration = typeMap.Declarations.FirstOrDefault(candidateTypeDeclaration => !candidateTypeDeclaration.Generated) ?? typeMap.Declarations[0];
    return Normalize(typeDeclaration.Path);
  }

  public static ImmutableArray<string> Folders(SliceMap sliceMap)
  {
    ArgumentNullException.ThrowIfNull(sliceMap);
    return
    [
      .. sliceMap.Types
        .SelectMany(typeMap => typeMap.Declarations)
        .Where(typeDeclaration => !typeDeclaration.Generated)
        .Select(typeDeclaration => FolderOf(Normalize(typeDeclaration.Path)))
        .Distinct(StringComparer.Ordinal)
        .Order(StringComparer.Ordinal),
    ];
  }

  public static string FolderOf(string? relativePath)
  {
    string path = Normalize(relativePath);
    int lastSlash = path.LastIndexOf('/');
    return lastSlash < 0 ? "" : path[..lastSlash];
  }

  private static string Normalize(string? path) => (path ?? "").Replace('\\', '/').Trim('/');
}
