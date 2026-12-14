#region Purpose
// What a reader returns for one model chain: its name, line, drawing, and diagnostics.
#endregion

#region Design
// A reading with an error diagnostic has no Svg: the catalog then keeps the last good drawing.
// Elements maps names drawn in the SVG (states, classes) to their click-to-copy reference.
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
);
