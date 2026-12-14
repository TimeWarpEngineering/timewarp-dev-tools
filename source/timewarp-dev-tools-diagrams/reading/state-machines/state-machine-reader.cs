#region Purpose
// Finds Ramani state machines (`Machine.Named<S, C>(name)...Build()`) in a C# file and draws each one.
#endregion

#region Design
// Syntax only: the chain is located by shape (root `Machine`, first call `Named`, last call
// `Build`), interpreted by StateMachineInterpreter, and drawn by StateMachineDrawing. A syntax error
// inside the chain, or an error from the interpreter's checks, leaves the reading without an SVG so
// the catalog keeps the last good one. A PeleException from the renderer is an error too.
#endregion

namespace TimeWarp.DevTools.Diagrams.Reading.StateMachines;

public sealed class StateMachineReader : IDiagramModelReader
{
  public DiagramKind DiagramKind => DiagramKind.StateMachine;

  public string Marker => "Machine.Named";

  public IEnumerable<ModelReading> Read(SourceFile sourceFile)
  {
    ArgumentNullException.ThrowIfNull(sourceFile);
    List<ModelReading> modelReadings = [];
    SyntaxNode rootSyntaxNode = sourceFile.SyntaxTree.GetRoot();
    foreach ((ImmutableArray<ChainCall> chainCalls, InvocationExpressionSyntax buildInvocationExpressionSyntax) in ChainSyntax.FindChains(rootSyntaxNode, "Machine"))
    {
      modelReadings.Add(ReadOne(sourceFile, chainCalls, buildInvocationExpressionSyntax));
    }

    return modelReadings;
  }

  private ModelReading ReadOne(SourceFile sourceFile, ImmutableArray<ChainCall> chainCalls, InvocationExpressionSyntax buildInvocationExpressionSyntax)
  {
    int line = chainCalls[0].Line;
    string fallbackName = ChainSyntax.ConstantString(chainCalls[0].Argument(0, "name")) ?? $"machine at line {line.ToString(CultureInfo.InvariantCulture)}";
    ImmutableArray<DiagramDiagnostic> syntaxErrors = sourceFile.SyntaxErrors(buildInvocationExpressionSyntax);
    if (!syntaxErrors.IsEmpty)
    {
      return new ModelReading(DiagramKind, fallbackName, line, null, null, syntaxErrors, ImmutableDictionary<string, string>.Empty);
    }

    (StateMachineModel? stateMachineModel, ImmutableArray<DiagramDiagnostic> diagnostics) = StateMachineInterpreter.Interpret(sourceFile, chainCalls);
    if (stateMachineModel is null || diagnostics.Any(diagramDiagnostic => diagramDiagnostic.IsError))
    {
      return new ModelReading(DiagramKind, stateMachineModel?.Name ?? fallbackName, line, null, null, diagnostics, ImmutableDictionary<string, string>.Empty);
    }

    StateMachineDrawing stateMachineDrawing = new(stateMachineModel);
    ImmutableDictionary<string, string>.Builder elementsBuilder = ImmutableDictionary.CreateBuilder<string, string>(StringComparer.Ordinal);
    foreach (MachineState machineState in stateMachineModel.AllStates())
    {
      elementsBuilder[stateMachineDrawing.IdOf(machineState.Name)] = DiagramReferences.Format(sourceFile.RelativePath, machineState.Line, machineState.Name);
    }

    foreach (MachinePseudostate machinePseudostate in stateMachineModel.Pseudostates)
    {
      elementsBuilder[stateMachineDrawing.IdOf(machinePseudostate.Name)] = DiagramReferences.Format(sourceFile.RelativePath, machinePseudostate.Line, machinePseudostate.Name);
    }

    try
    {
      RenderResult renderResult = stateMachineDrawing.Render();
      return new ModelReading(DiagramKind, stateMachineModel.Name, line, renderResult.Svg, stateMachineDrawing.Mermaid(), diagnostics, elementsBuilder.ToImmutable());
    }
    catch (PeleException peleException)
    {
      return new ModelReading(DiagramKind, stateMachineModel.Name, line, null, null, [.. diagnostics, DiagramDiagnostic.Error($"Pele could not draw the machine: {peleException.Message}", sourceFile.RelativePath, line)], ImmutableDictionary<string, string>.Empty);
    }
  }
}
