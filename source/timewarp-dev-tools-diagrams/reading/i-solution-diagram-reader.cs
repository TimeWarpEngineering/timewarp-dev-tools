#region Purpose
// The solution half of the provider contract: draw a diagram of the whole solution from its .slnx and
// project files (a package diagram, for example).
#endregion

#region Design
// Registered with AddSolutionDiagramReader. The catalog calls Read once per load and again when a
// project, solution, props or targets file changes; a .cs edit never re-reads it. Each reading
// becomes an entry whose file is the .slnx (DiagramEntry.IsSolutionDiagram), whose source pane shows
// the .slnx text, and which keeps its last good drawing when a later read has no Svg. A reader parses
// files only; it never restores, builds or runs the solution. It must not throw for a solution it
// cannot read; it returns a reading with error diagnostics.
#endregion

namespace TimeWarp.DevTools.Diagrams.Reading;

public interface ISolutionDiagramReader
{
  DiagramKind DiagramKind { get; }

  IEnumerable<ModelReading> Read(SolutionFile solutionFile);
}
