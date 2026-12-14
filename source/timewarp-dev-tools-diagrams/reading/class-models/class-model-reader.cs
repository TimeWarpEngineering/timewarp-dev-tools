#region Purpose
// Finds Ramani class models (`ClassModel.Named(name)...Build()`) in a C# file and draws each one.
#endregion

#region Design
// Syntax locates the chain; ClassModelReplay rebuilds the model on Ramani's own builder, so the
// drawing is TimeWarp.Ramani.Classes.Pele's RamaniClassDiagram.Render of a real definition.
// A syntax error in the chain, a constant the reader cannot read, or a Ramani validation error
// leaves the reading without an SVG, and the catalog keeps the last good one.
#endregion

namespace TimeWarp.DevTools.Diagrams.Reading.ClassModels;

public sealed class ClassModelReader : IDiagramModelReader
{
  public DiagramKind DiagramKind => DiagramKind.ClassModel;

  public string Marker => "ClassModel.Named";

  public IEnumerable<ModelReading> Read(SourceFile sourceFile)
  {
    ArgumentNullException.ThrowIfNull(sourceFile);
    List<ModelReading> modelReadings = [];
    foreach ((ImmutableArray<ChainCall> chainCalls, InvocationExpressionSyntax buildInvocationExpressionSyntax) in ChainSyntax.FindChains(sourceFile.SyntaxTree.GetRoot(), "ClassModel"))
    {
      modelReadings.Add(ReadOne(sourceFile, chainCalls, buildInvocationExpressionSyntax));
    }

    return modelReadings;
  }

  private ModelReading ReadOne(SourceFile sourceFile, ImmutableArray<ChainCall> chainCalls, InvocationExpressionSyntax buildInvocationExpressionSyntax)
  {
    int line = chainCalls[0].Line;
    string fallbackName = ChainSyntax.ConstantString(chainCalls[0].Argument(0, "name")) ?? $"class model at line {line.ToString(CultureInfo.InvariantCulture)}";
    ImmutableArray<DiagramDiagnostic> syntaxErrors = sourceFile.SyntaxErrors(buildInvocationExpressionSyntax);
    if (!syntaxErrors.IsEmpty)
    {
      return new ModelReading(DiagramKind, fallbackName, line, null, null, syntaxErrors, ImmutableDictionary<string, string>.Empty);
    }

    ClassModelReplayResult classModelReplayResult = ClassModelReplay.Replay(sourceFile, chainCalls);
    string name = classModelReplayResult.Name ?? fallbackName;
    if (classModelReplayResult.ClassModelDefinition is null)
    {
      return new ModelReading(DiagramKind, name, line, null, null, classModelReplayResult.Diagnostics, ImmutableDictionary<string, string>.Empty);
    }

    ImmutableDictionary<string, string> elements = classModelReplayResult.ElementLines.ToImmutableDictionary
    (
      keyValuePair => keyValuePair.Key,
      keyValuePair => DiagramReferences.Format(sourceFile.RelativePath, keyValuePair.Value, keyValuePair.Key),
      StringComparer.Ordinal
    );
    try
    {
      RenderResult renderResult = RamaniClassDiagram.Render(classModelReplayResult.ClassModelDefinition);
      return new ModelReading(DiagramKind, name, line, renderResult.Svg, null, classModelReplayResult.Diagnostics, elements);
    }
    catch (PeleException peleException)
    {
      return new ModelReading(DiagramKind, name, line, null, null, [.. classModelReplayResult.Diagnostics, DiagramDiagnostic.Error($"Pele could not draw the class model: {peleException.Message}", sourceFile.RelativePath, line)], ImmutableDictionary<string, string>.Empty);
    }
  }
}
