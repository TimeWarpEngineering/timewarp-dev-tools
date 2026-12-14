#region Purpose
// A fake solution provider: one box per project of the solution.
#endregion

#region Design
// A test double for the solution half of the provider contract (kind observed-package, order 0, so
// it leads the list). The reading is named "Observed packages" and sits at line 1 of the .slnx. Each
// project is a data-id box; its element reference points at the project file. It draws no Mermaid.
// It parses no file: SolutionFile already lists the project paths.
#endregion

namespace TimeWarp.DevTools.Diagrams.TestProviders;

public sealed class FakeObservedPackageReader : ISolutionDiagramReader
{
  public static readonly DiagramKind ObservedPackageDiagramKind = new("observed-package", "Observed Package Diagram", 0);

  public DiagramKind DiagramKind => ObservedPackageDiagramKind;

  public IEnumerable<ModelReading> Read(SolutionFile solutionFile)
  {
    ArgumentNullException.ThrowIfNull(solutionFile);
    string[] projects = [.. solutionFile.ProjectPaths.Order(StringComparer.Ordinal)];
    ImmutableDictionary<string, string> elements = projects.ToImmutableDictionary
    (
      projectPath => Path.GetFileNameWithoutExtension(projectPath),
      projectPath => DiagramReferences.Format(solutionFile.RelativePathOf(projectPath), 1, Path.GetFileNameWithoutExtension(projectPath))
    );

    const int Width = 360;
    int height = 20 + (projects.Length * 48);
    StringBuilder svgStringBuilder = new();
    svgStringBuilder.Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {Width} {height}\" width=\"{Width}\" height=\"{height}\">");
    for (int index = 0; index < projects.Length; index++)
    {
      string escaped = FakeSyntax.Escape(Path.GetFileNameWithoutExtension(projects[index]));
      svgStringBuilder.Append(CultureInfo.InvariantCulture, $"<g data-id=\"{escaped}\"><rect x=\"10\" y=\"{10 + (index * 48)}\" width=\"300\" height=\"36\" fill=\"transparent\" stroke=\"currentColor\"/><text x=\"20\" y=\"{33 + (index * 48)}\" fill=\"currentColor\">{escaped}</text></g>");
    }

    svgStringBuilder.Append("</svg>");
    yield return new ModelReading(ObservedPackageDiagramKind, "Observed packages", 1, svgStringBuilder.ToString(), null, [], elements);
  }
}
