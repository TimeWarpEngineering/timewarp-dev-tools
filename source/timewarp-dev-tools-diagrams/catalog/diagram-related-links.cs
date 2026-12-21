#region Purpose
// Which diagrams the Repo Explorer's type and slice panes link to: the diagrams that draw a type, and
// the diagrams whose model file sits in a slice's folders.
#endregion

#region Design
// Task 029. ForType walks the catalog in Groups order and, in each diagram, its element names in
// ordinal order whose name is the type's simple name (DiagramTypeLink.SimpleName). An element counts
// only when task 028's rule (DiagramTypeLink.ForElement, the model's folder, then its project, then
// the repository, one candidate or none) resolves it to the asked type: the same full name and the
// same declaring file (RelatedNode.DeclaringFile), so a namesake in another project is never offered.
// The link is the element's deep link (DiagramRoute.ElementSubPath), which opens the diagram with the
// element highlighted; one link per diagram, its first such element. ForFolders lists each diagram
// read from a C# file (not a solution diagram) whose file's folder is one of the slice's folders,
// exactly, as 028's first tier reads a folder, linked to the diagram (DiagramRoute.SubPath). Label is
// the diagram's name, Kind its kind's Title. Nothing here reads a domain or a diagram kind.
#endregion

namespace TimeWarp.DevTools.Diagrams.Catalog;

public static class DiagramRelatedLinks
{
  public static ImmutableArray<RelatedLink> ForType(RepositoryMap repositoryMap, DiagramCatalog diagramCatalog, string typeFullName, string? declaringFile)
  {
    ArgumentNullException.ThrowIfNull(repositoryMap);
    ArgumentNullException.ThrowIfNull(diagramCatalog);
    ArgumentNullException.ThrowIfNull(typeFullName);
    string simpleName = DiagramTypeLink.SimpleName(typeFullName);
    ImmutableArray<RelatedLink>.Builder relatedLinkBuilder = ImmutableArray.CreateBuilder<RelatedLink>();
    foreach (DiagramEntry diagramEntry in diagramCatalog.Groups().SelectMany(grouping => grouping))
    {
      string? elementName = diagramEntry.Elements.Keys
        .Where(name => string.Equals(name, simpleName, StringComparison.Ordinal))
        .Order(StringComparer.Ordinal)
        .FirstOrDefault(name => DiagramTypeLink.ForElement(repositoryMap, diagramEntry.RelativePath, name) is TypeMap typeMap
          && string.Equals(typeMap.FullName, typeFullName, StringComparison.Ordinal)
          && string.Equals(RelatedNode.DeclaringFile(typeMap), declaringFile, StringComparison.Ordinal));
      if (elementName is not null)
      {
        relatedLinkBuilder.Add(new RelatedLink(diagramEntry.Name, diagramEntry.DiagramKind.Title, Href(DiagramRoute.ElementSubPath(diagramEntry, elementName))));
      }
    }

    return relatedLinkBuilder.ToImmutable();
  }

  public static ImmutableArray<RelatedLink> ForFolders(DiagramCatalog diagramCatalog, IReadOnlyList<string> folders)
  {
    ArgumentNullException.ThrowIfNull(diagramCatalog);
    ArgumentNullException.ThrowIfNull(folders);
    HashSet<string> folderSet = new(folders, StringComparer.Ordinal);
    return
    [
      .. diagramCatalog.Groups()
        .SelectMany(grouping => grouping)
        .Where(diagramEntry => !diagramEntry.IsSolutionDiagram && diagramEntry.RelativePath is not null && folderSet.Contains(RelatedNode.FolderOf(diagramEntry.RelativePath)))
        .Select(diagramEntry => new RelatedLink(diagramEntry.Name, diagramEntry.DiagramKind.Title, Href(DiagramRoute.SubPath(diagramEntry)))),
    ];
  }

  private static string Href(string subPath) => "/" + DiagramsPlugin.PluginId + "/" + subPath;
}
