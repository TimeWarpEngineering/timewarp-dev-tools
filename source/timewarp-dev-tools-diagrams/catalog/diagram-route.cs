#region Purpose
// The Diagrams page's deep links: the sub-path of a diagram and of a drawn element under /diagrams,
// and the match of a sub-path back to an entry of the catalog.
#endregion

#region Design
// Task 028. Two shapes under the plugin's sub-path, in the style of the Repo Explorer's NodeRoute:
//   {kind}/{diagram}                       a diagram, by its kind's Slug and DiagramSlug
//   {kind}/{diagram}/elements/{element}    a drawn element of that diagram, by the slug of its name
// The empty sub-path is the page with its default selection. DiagramSlug is NodeRoute.Slug of the
// relative path without its extension, a /, and the model name (source/door-model/door-machine.cs
// and door give source-door-model-door-machine-door); a solution diagram, which has no file, is the
// slug of its name. The shell routes a plugin with {*SubPath:nonfile}, which refuses a last segment
// with a dot, and the slug folds every dot. A segment is escaped when the link is built, since a name
// can carry ? # or %, and unescaped then slugged when matched, so an upper-case or escaped link still
// finds its diagram. Matching walks the catalog's Groups order and takes the first entry whose kind
// and slug match; an element is the first of the entry's Elements, in ordinal order, whose name
// slugs alike.
// The repository is never in the URL: a link resolves against the catalog the host holds now. A
// sub-path of another shape, or one that names no diagram, is a DiagramRouteMatch with the plain
// not-found Message the page shows in the diagram column; nothing throws. A known
// diagram with an unknown element selects the diagram and carries a Message for the element.
#endregion

namespace TimeWarp.DevTools.Diagrams.Catalog;

public static class DiagramRoute
{
  public const string ElementsSegment = "elements";

  public static string DiagramSlug(DiagramEntry diagramEntry)
  {
    ArgumentNullException.ThrowIfNull(diagramEntry);
    string relativePath = (diagramEntry.RelativePath ?? "").Replace('\\', '/');
    string prefix = relativePath.Length == 0 ? "" : Path.ChangeExtension(relativePath, null) + "/";
    return NodeRoute.Slug(prefix + diagramEntry.Name);
  }

  public static string SubPath(DiagramEntry diagramEntry)
  {
    ArgumentNullException.ThrowIfNull(diagramEntry);
    return Uri.EscapeDataString(NodeRoute.Slug(diagramEntry.DiagramKind.Slug)) + "/" + Uri.EscapeDataString(DiagramSlug(diagramEntry));
  }

  public static string ElementSubPath(DiagramEntry diagramEntry, string elementName)
  {
    ArgumentNullException.ThrowIfNull(elementName);
    return SubPath(diagramEntry) + "/" + ElementsSegment + "/" + Uri.EscapeDataString(NodeRoute.Slug(elementName));
  }

  public static DiagramRouteMatch Match(DiagramCatalog diagramCatalog, string? subPath)
  {
    ArgumentNullException.ThrowIfNull(diagramCatalog);
    string trimmedSubPath = (subPath ?? "").Trim('/');
    string[] segments = [.. trimmedSubPath.Split('/', StringSplitOptions.RemoveEmptyEntries).Select(Uri.UnescapeDataString).Select(NodeRoute.Slug)];
    return segments switch
    {
      [] => new DiagramRouteMatch(trimmedSubPath, null, null, null),
      [string kindSlug, string diagramSlug] => MatchDiagram(diagramCatalog, trimmedSubPath, kindSlug, diagramSlug, null),
      [string kindSlug, string diagramSlug, ElementsSegment, string elementSlug] => MatchDiagram(diagramCatalog, trimmedSubPath, kindSlug, diagramSlug, elementSlug),
      _ => NotFound(trimmedSubPath),
    };
  }

  private static DiagramRouteMatch MatchDiagram(DiagramCatalog diagramCatalog, string subPath, string kindSlug, string diagramSlug, string? elementSlug)
  {
    DiagramEntry? diagramEntry = diagramCatalog.Groups()
      .SelectMany(grouping => grouping)
      .FirstOrDefault(diagramEntry => NodeRoute.Slug(diagramEntry.DiagramKind.Slug) == kindSlug && DiagramSlug(diagramEntry) == diagramSlug);
    if (diagramEntry is null)
    {
      return NotFound(subPath);
    }

    if (elementSlug is null)
    {
      return new DiagramRouteMatch(subPath, diagramEntry, null, null);
    }

    string? elementName = diagramEntry.Elements.Keys
      .Order(StringComparer.Ordinal)
      .FirstOrDefault(name => NodeRoute.Slug(name) == elementSlug);
    return elementName is null
      ? new DiagramRouteMatch(subPath, diagramEntry, null, $"No element “{elementSlug}” in the diagram {diagramEntry.Name}.")
      : new DiagramRouteMatch(subPath, diagramEntry, elementName, null);
  }

  private static DiagramRouteMatch NotFound(string subPath) =>
    new(subPath, null, null, $"The diagram “{subPath}” was not found in this repository.");
}

public sealed record DiagramRouteMatch(string SubPath, DiagramEntry? DiagramEntry, string? ElementName, string? Message)
{
  public bool IsDefault => SubPath.Length == 0;
}
