#region Purpose
// A fake class model provider: finds `ClassModel.Named("...")` chains and draws a box per class.
#endregion

#region Design
// A test double for the file half of the provider contract (kind class-model, order 20, marker
// ClassModel.Named). Classes are the first string arguments of Class and Enumeration calls. It has no
// Mermaid text, so the viewport offers no Copy Mermaid. A syntax error in the file yields an error
// reading with no Svg.
#endregion

namespace TimeWarp.DevTools.Diagrams.TestProviders;

public sealed class FakeClassModelReader : IDiagramModelReader
{
  public static readonly DiagramKind ClassModelDiagramKind = new("class-model", "Class Models", 20);

  public DiagramKind DiagramKind => ClassModelDiagramKind;

  public string Marker => "ClassModel.Named";

  public IEnumerable<ModelReading> Read(SourceFile sourceFile)
  {
    ArgumentNullException.ThrowIfNull(sourceFile);
    SyntaxNode rootSyntaxNode = sourceFile.SyntaxTree.GetRoot();
    ImmutableArray<DiagramDiagnostic> syntaxErrors = sourceFile.SyntaxErrors(rootSyntaxNode);
    foreach (InvocationExpressionSyntax namedInvocationExpressionSyntax in FakeSyntax.NamedCalls(rootSyntaxNode, "ClassModel"))
    {
      string name = FakeSyntax.ModelName(namedInvocationExpressionSyntax) ?? "unnamed";
      int line = SourceFile.LineOf(FakeSyntax.MethodToken(namedInvocationExpressionSyntax));
      if (!syntaxErrors.IsEmpty)
      {
        yield return new ModelReading(ClassModelDiagramKind, name, line, null, null, syntaxErrors, ImmutableDictionary<string, string>.Empty);
        continue;
      }

      List<(string Name, int Line)> classes =
      [
        .. FakeSyntax.ChainTop(namedInvocationExpressionSyntax).DescendantNodesAndSelf()
          .OfType<InvocationExpressionSyntax>()
          .Where(callInvocationExpressionSyntax => FakeSyntax.MethodName(callInvocationExpressionSyntax) is "Class" or "Enumeration")
          .Select(callInvocationExpressionSyntax => (Name: FakeSyntax.FirstArgumentName(callInvocationExpressionSyntax), Line: SourceFile.LineOf(FakeSyntax.MethodToken(callInvocationExpressionSyntax))))
          .Where(item => item.Name is not null)
          .Select(item => (item.Name!, item.Line)),
      ];
      ImmutableDictionary<string, string> elements = classes.ToImmutableDictionary(item => item.Name, item => DiagramReferences.Format(sourceFile.RelativePath, item.Line, item.Name));
      yield return new ModelReading(ClassModelDiagramKind, name, line, Svg(classes), null, [], elements);
    }
  }

  private static string Svg(List<(string Name, int Line)> classes)
  {
    const int Width = 360;
    int height = 20 + (classes.Count * 48);
    StringBuilder svgStringBuilder = new();
    svgStringBuilder.Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {Width} {height}\" width=\"{Width}\" height=\"{height}\">");
    for (int index = 0; index < classes.Count; index++)
    {
      string escaped = FakeSyntax.Escape(classes[index].Name);
      svgStringBuilder.Append(CultureInfo.InvariantCulture, $"<g data-id=\"{escaped}\"><rect x=\"10\" y=\"{10 + (index * 48)}\" width=\"300\" height=\"36\" fill=\"transparent\" stroke=\"currentColor\"/><text x=\"20\" y=\"{33 + (index * 48)}\" fill=\"currentColor\">{escaped}</text></g>");
    }

    svgStringBuilder.Append("</svg>");
    return svgStringBuilder.ToString();
  }
}
