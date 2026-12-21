#region Purpose
// A fake state machine provider: finds `Machine.Named("...")` chains and draws a box per state.
#endregion

#region Design
// A test double for the file half of the provider contract (kind state-machine, order 10, marker
// Machine.Named). It reads syntax only. States are the first arguments of State, Initial and Final
// calls; a transition is a GoTo call, owned by the State call nearest to it, with the type argument of
// the On call before it as its event. The drawing is one data-id box per state plus one text line
// per transition, so a live edit changes the SVG. A file with a syntax error, a GoTo to an
// undeclared state, or no Initial yields an error reading with no Svg, so the catalog's stale-drawing
// behaviour is exercised.
#endregion

namespace TimeWarp.DevTools.Diagrams.TestProviders;

public sealed class FakeStateMachineReader : IDiagramModelReader
{
  public static readonly DiagramKind StateMachineDiagramKind = new("state-machine", "State Machines", 10);

  public DiagramKind DiagramKind => StateMachineDiagramKind;

  public string Marker => "Machine.Named";

  public IEnumerable<ModelReading> Read(SourceFile sourceFile)
  {
    ArgumentNullException.ThrowIfNull(sourceFile);
    SyntaxNode rootSyntaxNode = sourceFile.SyntaxTree.GetRoot();
    ImmutableArray<DiagramDiagnostic> syntaxErrors = sourceFile.SyntaxErrors(rootSyntaxNode);
    foreach (InvocationExpressionSyntax namedInvocationExpressionSyntax in FakeSyntax.NamedCalls(rootSyntaxNode, "Machine"))
    {
      yield return ReadMachine(sourceFile, namedInvocationExpressionSyntax, syntaxErrors);
    }
  }

  private static ModelReading ReadMachine(SourceFile sourceFile, InvocationExpressionSyntax namedInvocationExpressionSyntax, ImmutableArray<DiagramDiagnostic> syntaxErrors)
  {
    string name = FakeSyntax.ModelName(namedInvocationExpressionSyntax) ?? "unnamed";
    int line = SourceFile.LineOf(FakeSyntax.MethodToken(namedInvocationExpressionSyntax));
    List<DiagramDiagnostic> diagnostics = [.. syntaxErrors];
    InvocationExpressionSyntax[] calls = [.. FakeSyntax.ChainTop(namedInvocationExpressionSyntax).DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>()];

    List<(string Name, int Line)> states = [];
    foreach (InvocationExpressionSyntax callInvocationExpressionSyntax in calls.Where(callInvocationExpressionSyntax => FakeSyntax.MethodName(callInvocationExpressionSyntax) is "State" or "Initial" or "Final"))
    {
      string? stateName = FakeSyntax.FirstArgumentName(callInvocationExpressionSyntax);
      if (stateName is not null && FakeSyntax.MethodName(callInvocationExpressionSyntax) == "State" && states.All(state => state.Name != stateName))
      {
        states.Add((stateName, SourceFile.LineOf(FakeSyntax.MethodToken(callInvocationExpressionSyntax))));
      }
    }

    HashSet<string> declared = [.. calls.Where(callInvocationExpressionSyntax => FakeSyntax.MethodName(callInvocationExpressionSyntax) is "State" or "Initial" or "Final").Select(FakeSyntax.FirstArgumentName).OfType<string>()];
    List<(string From, string To, string Event)> transitions = [];
    foreach (InvocationExpressionSyntax goToInvocationExpressionSyntax in calls.Where(callInvocationExpressionSyntax => FakeSyntax.MethodName(callInvocationExpressionSyntax) == "GoTo"))
    {
      string? target = FakeSyntax.FirstArgumentName(goToInvocationExpressionSyntax);
      (string? from, string eventName) = Owner(goToInvocationExpressionSyntax);
      if (target is null || from is null)
      {
        continue;
      }

      if (!declared.Contains(target))
      {
        diagnostics.Add(DiagramDiagnostic.Error($"State {from} goes to {target}, which is not declared.", sourceFile.RelativePath, SourceFile.LineOf(FakeSyntax.MethodToken(goToInvocationExpressionSyntax))));
      }

      transitions.Add((from, target, eventName));
    }

    InvocationExpressionSyntax? initialInvocationExpressionSyntax = calls
      .Where(callInvocationExpressionSyntax => FakeSyntax.MethodName(callInvocationExpressionSyntax) == "Initial" && !callInvocationExpressionSyntax.Ancestors().OfType<LambdaExpressionSyntax>().Any())
      .OrderBy(callInvocationExpressionSyntax => callInvocationExpressionSyntax.SpanStart)
      .FirstOrDefault();
    string? initial = initialInvocationExpressionSyntax is null ? null : FakeSyntax.FirstArgumentName(initialInvocationExpressionSyntax);
    if (initial is null)
    {
      diagnostics.Add(DiagramDiagnostic.Error($"Machine {name} has no Initial state.", sourceFile.RelativePath, line));
    }

    if (diagnostics.Any(diagramDiagnostic => diagramDiagnostic.IsError))
    {
      return new ModelReading(StateMachineDiagramKind, name, line, null, null, [.. diagnostics], ImmutableDictionary<string, string>.Empty);
    }

    ImmutableDictionary<string, string> elements = states.ToImmutableDictionary(state => state.Name, state => DiagramReferences.Format(sourceFile.RelativePath, state.Line, state.Name));
    return new ModelReading(StateMachineDiagramKind, name, line, Svg(states, transitions), Mermaid(initial!, transitions), [.. diagnostics], elements);
  }

  private static (string? State, string Event) Owner(InvocationExpressionSyntax goToInvocationExpressionSyntax)
  {
    string eventName = "";
    ExpressionSyntax? receiverExpressionSyntax = (goToInvocationExpressionSyntax.Expression as MemberAccessExpressionSyntax)?.Expression;
    while (receiverExpressionSyntax is InvocationExpressionSyntax invocationInvocationExpressionSyntax)
    {
      if (eventName.Length == 0 && invocationInvocationExpressionSyntax.Expression is MemberAccessExpressionSyntax { Name: GenericNameSyntax { Identifier.Text: "On" } genericGenericNameSyntax })
      {
        eventName = genericGenericNameSyntax.TypeArgumentList.Arguments[0].ToString();
      }

      if (FakeSyntax.MethodName(invocationInvocationExpressionSyntax) == "State")
      {
        return (FakeSyntax.FirstArgumentName(invocationInvocationExpressionSyntax), eventName);
      }

      receiverExpressionSyntax = (invocationInvocationExpressionSyntax.Expression as MemberAccessExpressionSyntax)?.Expression;
    }

    InvocationExpressionSyntax? enclosingInvocationExpressionSyntax = goToInvocationExpressionSyntax.Ancestors().OfType<InvocationExpressionSyntax>().FirstOrDefault(invocationInvocationExpressionSyntax => FakeSyntax.MethodName(invocationInvocationExpressionSyntax) == "State");
    return (enclosingInvocationExpressionSyntax is null ? null : FakeSyntax.FirstArgumentName(enclosingInvocationExpressionSyntax), eventName);
  }

  private static string Svg(List<(string Name, int Line)> states, List<(string From, string To, string Event)> transitions)
  {
    const int Width = 360;
    int height = 20 + (states.Count * 48) + (transitions.Count * 22) + 10;
    StringBuilder svgStringBuilder = new();
    svgStringBuilder.Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {Width} {height}\" width=\"{Width}\" height=\"{height}\">");
    for (int index = 0; index < states.Count; index++)
    {
      string escaped = FakeSyntax.Escape(states[index].Name);
      svgStringBuilder.Append(CultureInfo.InvariantCulture, $"<g data-id=\"{escaped}\"><rect x=\"10\" y=\"{10 + (index * 48)}\" width=\"300\" height=\"36\" fill=\"transparent\" stroke=\"currentColor\"/><text x=\"20\" y=\"{33 + (index * 48)}\" fill=\"currentColor\">{escaped}</text></g>");
    }

    for (int index = 0; index < transitions.Count; index++)
    {
      (string from, string to, string eventName) = transitions[index];
      svgStringBuilder.Append(CultureInfo.InvariantCulture, $"<text x=\"10\" y=\"{20 + (states.Count * 48) + (index * 22)}\" fill=\"currentColor\">{FakeSyntax.Escape($"{from} -> {to} : {eventName}")}</text>");
    }

    svgStringBuilder.Append("</svg>");
    return svgStringBuilder.ToString();
  }

  private static string Mermaid(string initial, List<(string From, string To, string Event)> transitions)
  {
    StringBuilder mermaidStringBuilder = new();
    mermaidStringBuilder.AppendLine("stateDiagram-v2");
    mermaidStringBuilder.AppendLine(CultureInfo.InvariantCulture, $"  [*] --> {initial}");
    foreach ((string from, string to, string eventName) in transitions)
    {
      mermaidStringBuilder.AppendLine(CultureInfo.InvariantCulture, $"  {from} --> {to} : {eventName}");
    }

    return mermaidStringBuilder.ToString();
  }
}
