#region Purpose
// The file half of the provider contract: find one kind of model in a C# file and draw each one.
#endregion

#region Design
// The platform ships no reader. A domain ships its readers in a provider package (Ramani's state
// machines and class models, for example) and registers them with AddDiagramModelReader, so a host
// that adds the provider sees its kinds in the sidebar with no catalog or page change.
// A reader can use SourceFile.Compilation?.GetSemanticModel(sourceFile.SyntaxTree) to resolve
// declarations in other files without executing the application. Marker is a
// plain-text hint (`Machine.Named`, `ClassModel.Named`): a file without it is skipped by this
// reader, which keeps a large repository fast. The catalog reports reader failures on the source file.
// ModelReading.DependencyPaths lists other files whose edits should trigger another read. Files in the
// compilation need no entry there. Each ModelReading names its own kind, so one reader
// may return more than one.
#endregion

namespace TimeWarp.DevTools.Diagrams.Reading;

public interface IDiagramModelReader
{
  string Marker { get; }

  IEnumerable<ModelReading> Read(SourceFile sourceFile);
}
