#region Purpose
// Replays one `ClassModel.Named(name)...Build()` chain, read from syntax, onto Ramani's own builder.
#endregion

#region Design
// The class-model DSL is not generic: every argument is a string or a configure lambda. So the
// reader does not re-implement Ramani: it calls the real ClassModelBuilder with the constants it
// reads, and Build() runs Ramani's DefinitionValidator. Its error (CM001...) is the diagnostic the
// page shows, at the Build line. Nothing from the repository is compiled or run; only DevTools'
// copy of TimeWarp.Ramani.Classes runs, on strings.
// Three calls cannot be replayed without the repository's types, and are skipped with a note:
// `.Apply(new Stereotype(...))`, `.ApplyProfile<T>()`, and an operation's `.Pre`/`.Post` lambdas.
// A typed `Operation<T>(...)` is replayed as the untyped `Operation(name, signature)` with its
// parameters and return type, and the model is replayed with `.Records(RecordEmission.Off)` so
// Ramani accepts untyped operations (CM018); the diagram draws both forms the same way.
// A call whose argument is not a constant, or that the builder refuses (ArgumentException), is an
// error at its line. A call the replay does not know is a warning and is skipped.
#endregion

namespace TimeWarp.DevTools.Diagrams.Reading.ClassModels;

public sealed class ClassModelReplay
{
  private readonly SourceFile SourceFile;
  private readonly List<DiagramDiagnostic> Diagnostics = [];
  private readonly Dictionary<string, int> ElementLines = new(StringComparer.Ordinal);

  private ClassModelReplay(SourceFile sourceFile)
  {
    SourceFile = sourceFile;
  }

  public static ClassModelReplayResult Replay(SourceFile sourceFile, ImmutableArray<ChainCall> chainCalls)
  {
    ArgumentNullException.ThrowIfNull(sourceFile);
    ClassModelReplay classModelReplay = new(sourceFile);
    ChainCall namedChainCall = chainCalls[0];
    string? name = ChainSyntax.ConstantString(namedChainCall.Argument(0, "name"));
    if (name is null)
    {
      classModelReplay.Error(namedChainCall, "The class model name is not a constant string, so it cannot be read without running the code.");
      return classModelReplay.Result(null, null);
    }

    ClassModelBuilder classModelBuilder;
    try
    {
      classModelBuilder = ClassModel.Named(name).Records(RecordEmission.Off);
    }
    catch (ArgumentException argumentException)
    {
      classModelReplay.Error(namedChainCall, argumentException.Message);
      return classModelReplay.Result(name, null);
    }

    int index = 1;
    ClassModelDefinition? classModelDefinition = classModelReplay.ModelLevel(chainCalls, ref index, classModelBuilder);
    return classModelReplay.Result(name, classModelDefinition);
  }

  private ClassModelReplayResult Result(string? name, ClassModelDefinition? classModelDefinition) =>
    new(name, Diagnostics.Any(diagramDiagnostic => diagramDiagnostic.IsError) ? null : classModelDefinition, [.. Diagnostics], ElementLines.ToImmutableDictionary(StringComparer.Ordinal));

  private ClassModelDefinition? ModelLevel(ImmutableArray<ChainCall> chainCalls, ref int index, ClassModelBuilder classModelBuilder)
  {
    while (index < chainCalls.Length)
    {
      ChainCall chainCall = chainCalls[index++];
      try
      {
        switch (chainCall.Name)
        {
          case "Class":
          case "Abstract":
            if (Constant(chainCall, 0, "name") is not string className)
            {
              break;
            }

            ElementLines.TryAdd(className, chainCall.Line);
            ClassBuilder classBuilder = chainCall.Name == "Class" ? classModelBuilder.Class(className) : classModelBuilder.Abstract(className);
            if (ChainSyntax.Lambda(chainCall.Argument(1, "configure")) is LambdaExpressionSyntax classLambdaExpressionSyntax)
            {
              ClassLambda(classLambdaExpressionSyntax, classBuilder);
              classBuilder.Done();
            }
            else
            {
              ClassLevel(chainCalls, ref index, classBuilder, fluent: true);
            }

            break;
          case "Enumeration":
            if (Constant(chainCall, 0, "name") is not string enumerationName)
            {
              break;
            }

            ElementLines.TryAdd(enumerationName, chainCall.Line);
            EnumerationBuilder enumerationBuilder = classModelBuilder.Enumeration(enumerationName);
            if (ChainSyntax.Lambda(chainCall.Argument(1, "configure")) is LambdaExpressionSyntax enumerationLambdaExpressionSyntax)
            {
              foreach (ImmutableArray<ChainCall> lambdaChainCalls in ChainSyntax.LambdaChains(enumerationLambdaExpressionSyntax))
              {
                int lambdaIndex = 0;
                EnumerationLevel(lambdaChainCalls, ref lambdaIndex, enumerationBuilder, fluent: false);
              }

              enumerationBuilder.Done();
            }
            else
            {
              EnumerationLevel(chainCalls, ref index, enumerationBuilder, fluent: true);
            }

            break;
          case "Association":
          case "Aggregation":
          case "Composition":
            Association(chainCall, classModelBuilder);
            break;
          case "Generalization":
            if (Constant(chainCall, 0, "specific") is string specific && Constant(chainCall, 1, "general") is string general)
            {
              classModelBuilder.Generalization(specific, general);
              SkipApplies(chainCall.Argument(2, "configure"));
            }

            break;
          case "Records":
            break;
          case "ApplyProfile":
            Note(chainCall, $"ApplyProfile<{chainCall.TypeArgumentText(0)}>() needs the profile type, so its stereotypes are not drawn.");
            break;
          case "Build":
            try
            {
              return classModelBuilder.Build();
            }
            catch (InvalidOperationException invalidOperationException)
            {
              Error(chainCall, $"Ramani: {invalidOperationException.Message}");
              return null;
            }

          default:
            Unknown(chainCall);
            break;
        }
      }
      catch (ArgumentException argumentException)
      {
        Error(chainCall, $"Ramani: {argumentException.Message}");
      }
      catch (InvalidOperationException invalidOperationException)
      {
        Error(chainCall, $"Ramani: {invalidOperationException.Message}");
      }
    }

    return null;
  }

  private void ClassLambda(LambdaExpressionSyntax lambdaExpressionSyntax, ClassBuilder classBuilder)
  {
    foreach (ImmutableArray<ChainCall> chainCalls in ChainSyntax.LambdaChains(lambdaExpressionSyntax))
    {
      int index = 0;
      ClassLevel(chainCalls, ref index, classBuilder, fluent: false);
    }
  }

  private void ClassLevel(ImmutableArray<ChainCall> chainCalls, ref int index, ClassBuilder classBuilder, bool fluent)
  {
    while (index < chainCalls.Length)
    {
      ChainCall chainCall = chainCalls[index++];
      switch (chainCall.Name)
      {
        case "Done":
          if (fluent)
          {
            classBuilder.Done();
            return;
          }

          break;
        case "Attribute":
          Attribute(chainCall, classBuilder);
          break;
        case "Invariant":
          if (Constant(chainCall, 0, "name") is string invariantName && Constant(chainCall, 1, "predicate") is string predicate)
          {
            classBuilder.Invariant(invariantName, predicate);
          }

          break;
        case "Operation":
          if (Constant(chainCall, 0, "name") is not string operationName)
          {
            break;
          }

          List<ChainCall> signatureChainCalls = [];
          if (ChainSyntax.Lambda(chainCall.Argument(1, "configure")) is LambdaExpressionSyntax operationLambdaExpressionSyntax)
          {
            foreach (ImmutableArray<ChainCall> lambdaChainCalls in ChainSyntax.LambdaChains(operationLambdaExpressionSyntax))
            {
              signatureChainCalls.AddRange(lambdaChainCalls);
            }
          }
          else if (chainCall.TypeArguments.Length > 0)
          {
            while (index < chainCalls.Length && chainCalls[index].Name != "Done")
            {
              signatureChainCalls.Add(chainCalls[index++]);
            }

            index++;
          }

          Operation(classBuilder, operationName, signatureChainCalls);
          break;
        case "Apply":
          Note(chainCall, "Apply(new ...) needs the stereotype type, so the stereotype is not drawn.");
          break;
        default:
          Unknown(chainCall);
          break;
      }
    }

    if (fluent)
    {
      classBuilder.Done();
    }
  }

  private void Operation(ClassBuilder classBuilder, string operationName, List<ChainCall> signatureChainCalls)
  {
    List<(string Kind, string Name, string TypeName, string Multiplicity)> signature = [];
    foreach (ChainCall signatureChainCall in signatureChainCalls)
    {
      switch (signatureChainCall.Name)
      {
        case "Parameter":
          if (Constant(signatureChainCall, 0, "name") is string parameterName && Constant(signatureChainCall, 1, "typeName") is string parameterType)
          {
            signature.Add(("Parameter", parameterName, parameterType, ChainSyntax.ConstantString(signatureChainCall.Argument(2, "multiplicity")) ?? "1"));
          }

          break;
        case "Returns":
          if (Constant(signatureChainCall, 0, "typeName") is string returnType)
          {
            signature.Add(("Returns", "", returnType, ChainSyntax.ConstantString(signatureChainCall.Argument(1, "multiplicity")) ?? "1"));
          }

          break;
        case "Pre":
        case "Post":
        case "Guarded":
          break;
        default:
          Unknown(signatureChainCall);
          break;
      }
    }

    classBuilder.Operation
    (
      operationName,
      operationSignatureBuilder =>
      {
        foreach ((string kind, string name, string typeName, string multiplicity) in signature)
        {
          if (kind == "Parameter")
          {
            operationSignatureBuilder.Parameter(name, typeName, multiplicity);
          }
          else
          {
            operationSignatureBuilder.Returns(typeName, multiplicity);
          }
        }
      }
    );
  }

  private void Attribute(ChainCall chainCall, ClassBuilder classBuilder)
  {
    if (Constant(chainCall, 0, "name") is not string attributeName || Constant(chainCall, 1, "typeName") is not string typeName)
    {
      return;
    }

    ArgumentSyntax? secondArgumentSyntax = chainCall.Argument(2, "multiplicity", "configure");
    string multiplicity = "1";
    LambdaExpressionSyntax? configureLambdaExpressionSyntax = ChainSyntax.Lambda(secondArgumentSyntax);
    if (secondArgumentSyntax is not null && configureLambdaExpressionSyntax is null)
    {
      multiplicity = ChainSyntax.ConstantString(secondArgumentSyntax) ?? NotConstant(chainCall, "multiplicity") ?? "1";
      configureLambdaExpressionSyntax = ChainSyntax.Lambda(chainCall.Argument(3, "configure"));
    }

    bool derived = false;
    if (configureLambdaExpressionSyntax is not null)
    {
      foreach (ImmutableArray<ChainCall> lambdaChainCalls in ChainSyntax.LambdaChains(configureLambdaExpressionSyntax))
      {
        foreach (ChainCall lambdaChainCall in lambdaChainCalls)
        {
          switch (lambdaChainCall.Name)
          {
            case "Derived":
              derived = true;
              break;
            case "Apply":
              Note(lambdaChainCall, "Apply(new ...) needs the stereotype type, so the stereotype is not drawn.");
              break;
            default:
              Unknown(lambdaChainCall);
              break;
          }
        }
      }
    }

    if (derived)
    {
      classBuilder.Attribute(attributeName, typeName, multiplicity, static attributeBuilder => attributeBuilder.Derived());
    }
    else
    {
      classBuilder.Attribute(attributeName, typeName, multiplicity);
    }
  }

  private void EnumerationLevel(ImmutableArray<ChainCall> chainCalls, ref int index, EnumerationBuilder enumerationBuilder, bool fluent)
  {
    while (index < chainCalls.Length)
    {
      ChainCall chainCall = chainCalls[index++];
      switch (chainCall.Name)
      {
        case "Literal":
          if (Constant(chainCall, 0, "name") is string literal)
          {
            enumerationBuilder.Literal(literal);
          }

          break;
        case "Apply":
          Note(chainCall, "Apply(new ...) needs the stereotype type, so the stereotype is not drawn.");
          break;
        case "Done":
          if (fluent)
          {
            enumerationBuilder.Done();
            return;
          }

          break;
        default:
          Unknown(chainCall);
          break;
      }
    }

    if (fluent)
    {
      enumerationBuilder.Done();
    }
  }

  private void Association(ChainCall chainCall, ClassModelBuilder classModelBuilder)
  {
    string[] names = chainCall.Name == "Association"
      ? ["type1", "role1", "multiplicity1", "type2", "role2", "multiplicity2"]
      : ["whole", "wholeRole", "wholeMultiplicity", "part", "partRole", "partMultiplicity"];
    string[] values = new string[6];
    for (int position = 0; position < 6; position++)
    {
      if (Constant(chainCall, position, names[position]) is not string value)
      {
        return;
      }

      values[position] = value;
    }

    string[] endNames = chainCall.Name == "Association" ? ["end1", "end2"] : ["wholeEnd", "partEnd"];
    bool end1NonNavigable = NonNavigable(chainCall.Argument(6, endNames[0]));
    bool end2NonNavigable = NonNavigable(chainCall.Argument(7, endNames[1]));
    SkipApplies(chainCall.Argument(8, "configure"));
    Action<AssociationEndBuilder>? end1 = end1NonNavigable ? static associationEndBuilder => associationEndBuilder.NonNavigable() : null;
    Action<AssociationEndBuilder>? end2 = end2NonNavigable ? static associationEndBuilder => associationEndBuilder.NonNavigable() : null;
    _ = chainCall.Name switch
    {
      "Aggregation" => classModelBuilder.Aggregation(values[0], values[1], values[2], values[3], values[4], values[5], end1, end2),
      "Composition" => classModelBuilder.Composition(values[0], values[1], values[2], values[3], values[4], values[5], end1, end2),
      _ => classModelBuilder.Association(values[0], values[1], values[2], values[3], values[4], values[5], end1, end2),
    };
  }

  private bool NonNavigable(ArgumentSyntax? argumentSyntax)
  {
    if (ChainSyntax.Lambda(argumentSyntax) is not LambdaExpressionSyntax lambdaExpressionSyntax)
    {
      return false;
    }

    bool nonNavigable = false;
    foreach (ChainCall chainCall in ChainSyntax.LambdaChains(lambdaExpressionSyntax).SelectMany(chainCalls => chainCalls))
    {
      if (chainCall.Name == "NonNavigable")
      {
        nonNavigable = true;
      }
      else if (chainCall.Name == "Apply")
      {
        Note(chainCall, "Apply(new ...) needs the stereotype type, so the stereotype is not drawn.");
      }
    }

    return nonNavigable;
  }

  private void SkipApplies(ArgumentSyntax? argumentSyntax)
  {
    if (ChainSyntax.Lambda(argumentSyntax) is LambdaExpressionSyntax lambdaExpressionSyntax)
    {
      foreach (ChainCall chainCall in ChainSyntax.LambdaChains(lambdaExpressionSyntax).SelectMany(chainCalls => chainCalls))
      {
        Note(chainCall, $"{chainCall.Name}(...) needs the repository's types, so it is not drawn.");
      }
    }
  }

  private string? Constant(ChainCall chainCall, int position, string name)
  {
    ArgumentSyntax? argumentSyntax = chainCall.Argument(position, name);
    string? value = ChainSyntax.ConstantString(argumentSyntax);
    return value ?? NotConstant(chainCall, name);
  }

  private string? NotConstant(ChainCall chainCall, string name)
  {
    Error(chainCall, $"{chainCall.Name}: the argument {name} is not a constant string, so it cannot be read without running the code.");
    return null;
  }

  private void Error(ChainCall chainCall, string message) =>
    Diagnostics.Add(DiagramDiagnostic.Error(message, SourceFile.RelativePath, chainCall.Line));

  private void Note(ChainCall chainCall, string message) =>
    Diagnostics.Add(DiagramDiagnostic.Info(message, SourceFile.RelativePath, chainCall.Line));

  private void Unknown(ChainCall chainCall) =>
    Diagnostics.Add(DiagramDiagnostic.Warning($"{chainCall.Name}(...) is not read by the diagram reader and is not drawn.", SourceFile.RelativePath, chainCall.Line));
}

public sealed record ClassModelReplayResult
(
  string? Name,
  ClassModelDefinition? ClassModelDefinition,
  ImmutableArray<DiagramDiagnostic> Diagnostics,
  ImmutableDictionary<string, int> ElementLines
);
