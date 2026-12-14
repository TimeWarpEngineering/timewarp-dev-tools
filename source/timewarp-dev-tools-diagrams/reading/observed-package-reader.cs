#region Purpose
// Draws the observed package diagram of a repository's .slnx with TimeWarp.Muundo and Muundo.Pele.
#endregion

#region Design
// SolutionReader.Read parses the solution and project files (and obj/project.assets.json when it is
// there); it does not build or restore. Every repository with a .slnx has this diagram, so the page
// always has something to show. A read or draw failure is an error on the entry, which keeps the
// last good drawing like any other kind. Elements maps each project name (the Muundo node id) to its
// project file, so a click copies `source/app/app.csproj:1 — app`.
// Source is the .slnx text, for the source pane.
#endregion

namespace TimeWarp.DevTools.Diagrams.Reading;

public static class ObservedPackageReader
{
  public const string Name = "Observed packages";

  public static DiagramEntry Read(string repositoryRoot, string solutionPath, IEnumerable<string> projectPaths)
  {
    ArgumentNullException.ThrowIfNull(projectPaths);
    string relativePath = RelativePath(repositoryRoot, solutionPath);
    string id = DiagramEntry.IdFor(DiagramKind.ObservedPackage, relativePath, Name);
    string? source = null;
    try
    {
      source = File.ReadAllText(solutionPath);
      SolutionReadResult solutionReadResult = SolutionReader.Read(solutionPath);
      RenderResult renderResult = ObservedPackageDiagram.Render(solutionReadResult.Graph, new PackageDiagramOptions { OmitPackageNodes = true });
      ImmutableArray<DiagramDiagnostic> diagnostics =
      [
        .. solutionReadResult.MissingProjects.Select(missingProject => DiagramDiagnostic.Warning($"Missing project: {missingProject}", relativePath, 0)),
        .. solutionReadResult.UnresolvedReferences.Select(unresolvedReference => DiagramDiagnostic.Info($"Unresolved reference: {unresolvedReference}", relativePath, 0)),
      ];
      ImmutableDictionary<string, string>.Builder elementsBuilder = ImmutableDictionary.CreateBuilder<string, string>(StringComparer.Ordinal);
      foreach (string projectPath in projectPaths)
      {
        string projectName = Path.GetFileNameWithoutExtension(projectPath);
        elementsBuilder[projectName] = DiagramReferences.Format(RelativePath(repositoryRoot, projectPath), 1, projectName);
      }

      return new DiagramEntry
      {
        Id = id,
        DiagramKind = DiagramKind.ObservedPackage,
        Name = Name,
        FilePath = solutionPath,
        RelativePath = relativePath,
        Line = 1,
        Svg = renderResult.Svg,
        Source = source,
        Diagnostics = diagnostics,
        Elements = elementsBuilder.ToImmutable(),
      };
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException or FormatException or System.Xml.XmlException or PeleException)
    {
      return new DiagramEntry
      {
        Id = id,
        DiagramKind = DiagramKind.ObservedPackage,
        Name = Name,
        FilePath = solutionPath,
        RelativePath = relativePath,
        Line = 1,
        Source = source,
        Diagnostics = [DiagramDiagnostic.Error($"Muundo could not read the solution: {exception.Message}", relativePath, 0)],
      };
    }
  }

  public static string RelativePath(string repositoryRoot, string path) =>
    Path.GetRelativePath(repositoryRoot, path).Replace('\\', '/');
}
