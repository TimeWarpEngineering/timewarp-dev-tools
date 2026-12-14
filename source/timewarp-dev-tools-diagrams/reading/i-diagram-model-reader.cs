#region Purpose
// The seam one Ramani model kind plugs into: find its chains in a C# file and draw each one.
#endregion

#region Design
// A reader works on syntax only: it never compiles or runs the repository's code. Marker is a
// plain-text hint (`Machine.Named`, `ClassModel.Named`): a file without it is not parsed for this
// kind, which keeps a large repository fast. A reader must not throw for a bad chain; it returns a
// reading with error diagnostics. The plugin registers readers with TryAddEnumerable, so a reader
// for a new kind (Ramani task 048) is one more service.
#endregion

namespace TimeWarp.DevTools.Diagrams.Reading;

public interface IDiagramModelReader
{
  DiagramKind DiagramKind { get; }

  string Marker { get; }

  IEnumerable<ModelReading> Read(SourceFile sourceFile);
}
