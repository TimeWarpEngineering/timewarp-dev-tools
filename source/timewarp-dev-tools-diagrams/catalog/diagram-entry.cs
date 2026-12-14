#region Purpose
// One diagram in the catalog: what it is, where it was read from, and its latest drawing.
#endregion

#region Design
// Id is stable across re-reads of the same model (kind, file, model name), so the page keeps the
// selection and the viewport keeps its pan and zoom when the file changes.
// Svg is the last good drawing. IsStale is true when the latest read failed (a syntax error, an
// unreadable model, a provider's validation error): the Svg is then the previous good one and the
// page dims it under the error Diagnostics. Svg is null only when the model never drew.
// Source is the model's whole file as read, for the read-only source pane.
// Elements maps a drawn element's name (a state, a class, a project) to its click-to-copy reference.
// Mermaid is set when the reader's kind has a Mermaid emitter.
// IsSolutionDiagram: the entry came from an ISolutionDiagramReader (drawn from the .slnx and project
// files), not from one C# file. A live edit of a .cs file never replaces it; a project or solution
// change redraws it. The page prefers a model (not a solution diagram) as its first selection.
// IsTestModel: the model's file is under a tests folder (the relative path starts with tests/ or holds
// /tests/), so the sidebar can hide test models.
// KeepDrawingOf: a failed read keeps the previous drawing, dimmed, with the new diagnostics and source.
#endregion

namespace TimeWarp.DevTools.Diagrams.Catalog;

public sealed record DiagramEntry
{
  public required string Id { get; init; }

  public required DiagramKind DiagramKind { get; init; }

  public required string Name { get; init; }

  public string? FilePath { get; init; }

  public string? RelativePath { get; init; }

  public int Line { get; init; }

  public string? Svg { get; init; }

  public string? Mermaid { get; init; }

  public bool IsStale { get; init; }

  public bool IsSolutionDiagram { get; init; }

  public string? Source { get; init; }

  public ImmutableArray<DiagramDiagnostic> Diagnostics { get; init; } = [];

  public ImmutableDictionary<string, string> Elements { get; init; } = ImmutableDictionary<string, string>.Empty;

  public bool HasErrors => Diagnostics.Any(diagramDiagnostic => diagramDiagnostic.IsError);

  public string Reference => DiagramReferences.Format(RelativePath, Line, Name);

  public bool IsTestModel => IsTestPath(RelativePath);

  public static bool IsTestPath(string? relativePath)
  {
    string path = (relativePath ?? "").Replace('\\', '/');
    return path.StartsWith("tests/", StringComparison.OrdinalIgnoreCase) || path.Contains("/tests/", StringComparison.OrdinalIgnoreCase);
  }

  public static string IdFor(DiagramKind diagramKind, string? relativePath, string name)
  {
    ArgumentNullException.ThrowIfNull(diagramKind);
    return $"{diagramKind.Slug}:{relativePath}:{name}";
  }

  public DiagramEntry KeepDrawingOf(DiagramEntry? previousDiagramEntry)
  {
    if (Svg is not null || previousDiagramEntry?.Svg is null)
    {
      return this;
    }

    return this with
    {
      Svg = previousDiagramEntry.Svg,
      Mermaid = previousDiagramEntry.Mermaid,
      Elements = previousDiagramEntry.Elements,
      IsStale = true,
    };
  }
}
