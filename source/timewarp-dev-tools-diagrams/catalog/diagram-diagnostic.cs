#region Purpose
// One problem found while reading or drawing a diagram, with the place in the source it points at.
#endregion

#region Design
// RelativePath is relative to the repository root, with forward slashes, so a reference pasted into
// an agent session reads the same on every machine. Line is 1-based; 0 means the whole file.
// Reference is the click-to-copy text: `path/to/file.cs:42 — message`.
// DiagramReferences.RelativePath makes that repository-relative, forward-slash path.
#endregion

namespace TimeWarp.DevTools.Diagrams.Catalog;

public enum DiagramDiagnosticSeverity
{
  Info,
  Warning,
  Error,
}

public sealed record DiagramDiagnostic(DiagramDiagnosticSeverity DiagramDiagnosticSeverity, string Message, string? RelativePath, int Line)
{
  public bool IsError => DiagramDiagnosticSeverity == DiagramDiagnosticSeverity.Error;

  public string Reference => DiagramReferences.Format(RelativePath, Line, Message);

  public static DiagramDiagnostic Error(string message, string? relativePath, int line) =>
    new(DiagramDiagnosticSeverity.Error, message, relativePath, line);

  public static DiagramDiagnostic Warning(string message, string? relativePath, int line) =>
    new(DiagramDiagnosticSeverity.Warning, message, relativePath, line);

  public static DiagramDiagnostic Info(string message, string? relativePath, int line) =>
    new(DiagramDiagnosticSeverity.Info, message, relativePath, line);
}

public static class DiagramReferences
{
  public static string RelativePath(string repositoryRoot, string path) =>
    Path.GetRelativePath(repositoryRoot, path).Replace('\\', '/');

  public static string Format(string? relativePath, int line, string name)
  {
    string place = relativePath is null ? "" : line > 0 ? $"{relativePath}:{line.ToString(CultureInfo.InvariantCulture)}" : relativePath;
    return place.Length == 0 ? name : $"{place} — {name}";
  }
}
