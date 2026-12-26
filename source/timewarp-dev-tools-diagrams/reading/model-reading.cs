#region Purpose
// What a reader returns for one model: its kind, name, line, drawing, and diagnostics.
#endregion

#region Design
// Other files under the watched repository, absolute or relative to the repository root.
// A reading with an error diagnostic has no Svg: the catalog then keeps the last good drawing.
// Elements maps names drawn in the SVG (states, classes, projects) to their click-to-copy reference;
// DiagramReferences.Format builds one. The viewport matches an SVG element's data-id against it.
#endregion

namespace TimeWarp.DevTools.Diagrams.Reading;

public sealed record ModelReading
(
  DiagramKind DiagramKind,
  string Name,
  int Line,
  string? Svg,
  string? Mermaid,
  ImmutableArray<DiagramDiagnostic> Diagnostics,
  ImmutableDictionary<string, string> Elements
)
{
  public ImmutableArray<string> DependencyPaths { get; init; } = [];
}
