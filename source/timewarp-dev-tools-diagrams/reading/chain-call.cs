#region Purpose
// One method call in a fluent chain, and the helpers that read a chain from C# syntax.
#endregion

#region Design
// `Machine.Named<S, C>("door").Initial(S.A).Build()` is nested invocations, innermost first in the
// tree. Flatten walks from the outer call inward and returns the calls in source order plus the
// root the chain starts from (`Machine`, or a lambda parameter `state`). Only a member-access call
// continues a chain; anything else (a local, a method result) is the root.
// FindChains finds each outermost `<Root>.Named(...)...Build()` chain in a file: the Build call whose
// chain root names the model entry type (`Machine`, `ClassModel`, or a qualified name ending in one).
// The readers interpret arguments from syntax: a string literal, a constant-only interpolated
// string, nameof(x), and an enum member (`DoorState.Closed` reads as `Closed`). Anything else is
// not constant and the reader reports it. LambdaChains returns the chains a configure lambda's body
// runs on its parameter, for an expression body or a block of statements. Describe is a guard's or a
// behavior's source text on one line, cut to a label's length.
#endregion

namespace TimeWarp.DevTools.Diagrams.Reading;

public sealed record ChainCall(string Name, ImmutableArray<TypeSyntax> TypeArguments, ImmutableArray<ArgumentSyntax> Arguments, InvocationExpressionSyntax InvocationExpressionSyntax)
{
  public int Line => SourceFile.LineOf(InvocationExpressionSyntax.Expression is MemberAccessExpressionSyntax memberAccessExpressionSyntax ? memberAccessExpressionSyntax.Name : InvocationExpressionSyntax);

  public ArgumentSyntax? Argument(int position, params string[] names)
  {
    foreach (ArgumentSyntax argumentSyntax in Arguments)
    {
      if (argumentSyntax.NameColon is NameColonSyntax nameColonSyntax && names.Contains(nameColonSyntax.Name.Identifier.Text, StringComparer.Ordinal))
      {
        return argumentSyntax;
      }
    }

    int index = 0;
    foreach (ArgumentSyntax argumentSyntax in Arguments)
    {
      if (argumentSyntax.NameColon is not null)
      {
        continue;
      }

      if (index == position)
      {
        return argumentSyntax;
      }

      index++;
    }

    return null;
  }

  public string TypeArgumentText(int position) =>
    position < TypeArguments.Length ? ChainSyntax.ShortTypeName(TypeArguments[position]) : "";
}

public static class ChainSyntax
{
  public static ImmutableArray<ChainCall> Flatten(ExpressionSyntax expressionSyntax, out ExpressionSyntax rootExpressionSyntax)
  {
    ArgumentNullException.ThrowIfNull(expressionSyntax);
    List<ChainCall> chainCalls = [];
    ExpressionSyntax currentExpressionSyntax = expressionSyntax;
    while (currentExpressionSyntax is InvocationExpressionSyntax invocationExpressionSyntax
      && invocationExpressionSyntax.Expression is MemberAccessExpressionSyntax memberAccessExpressionSyntax)
    {
      ImmutableArray<TypeSyntax> typeArguments = memberAccessExpressionSyntax.Name is GenericNameSyntax genericNameSyntax
        ? [.. genericNameSyntax.TypeArgumentList.Arguments]
        : [];
      chainCalls.Add(new ChainCall(memberAccessExpressionSyntax.Name.Identifier.Text, typeArguments, [.. invocationExpressionSyntax.ArgumentList.Arguments], invocationExpressionSyntax));
      currentExpressionSyntax = memberAccessExpressionSyntax.Expression;
    }

    chainCalls.Reverse();
    rootExpressionSyntax = currentExpressionSyntax;
    return [.. chainCalls];
  }

  public static IEnumerable<(ImmutableArray<ChainCall> ChainCalls, InvocationExpressionSyntax BuildInvocation)> FindChains(SyntaxNode rootSyntaxNode, string entryTypeName)
  {
    ArgumentNullException.ThrowIfNull(rootSyntaxNode);
    foreach (InvocationExpressionSyntax invocationExpressionSyntax in rootSyntaxNode.DescendantNodes().OfType<InvocationExpressionSyntax>())
    {
      if (invocationExpressionSyntax.Expression is not MemberAccessExpressionSyntax { Name.Identifier.Text: "Build" })
      {
        continue;
      }

      if (invocationExpressionSyntax.Parent is MemberAccessExpressionSyntax)
      {
        continue;
      }

      ImmutableArray<ChainCall> chainCalls = Flatten(invocationExpressionSyntax, out ExpressionSyntax rootExpressionSyntax);
      if (chainCalls.Length < 2 || chainCalls[0].Name != "Named" || !NamesType(rootExpressionSyntax, entryTypeName))
      {
        continue;
      }

      yield return (chainCalls, invocationExpressionSyntax);
    }
  }

  public static bool NamesType(ExpressionSyntax expressionSyntax, string typeName) => expressionSyntax switch
  {
    IdentifierNameSyntax identifierNameSyntax => identifierNameSyntax.Identifier.Text == typeName,
    MemberAccessExpressionSyntax memberAccessExpressionSyntax => memberAccessExpressionSyntax.Name.Identifier.Text == typeName,
    AliasQualifiedNameSyntax aliasQualifiedNameSyntax => aliasQualifiedNameSyntax.Name.Identifier.Text == typeName,
    _ => false,
  };

  public static string? ConstantString(ArgumentSyntax? argumentSyntax) => argumentSyntax is null ? null : ConstantString(argumentSyntax.Expression);

  public static string? ConstantString(ExpressionSyntax expressionSyntax)
  {
    ArgumentNullException.ThrowIfNull(expressionSyntax);
    switch (expressionSyntax)
    {
      case LiteralExpressionSyntax literalExpressionSyntax when literalExpressionSyntax.IsKind(SyntaxKind.StringLiteralExpression):
        return literalExpressionSyntax.Token.ValueText;
      case InterpolatedStringExpressionSyntax interpolatedStringExpressionSyntax
        when interpolatedStringExpressionSyntax.Contents.All(content => content is InterpolatedStringTextSyntax):
        return string.Concat(interpolatedStringExpressionSyntax.Contents.Cast<InterpolatedStringTextSyntax>().Select(text => text.TextToken.ValueText));
      case InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.Text: "nameof" } } nameofInvocationExpressionSyntax
        when nameofInvocationExpressionSyntax.ArgumentList.Arguments.Count == 1:
        return LastName(nameofInvocationExpressionSyntax.ArgumentList.Arguments[0].Expression);
      case BinaryExpressionSyntax binaryExpressionSyntax when binaryExpressionSyntax.IsKind(SyntaxKind.AddExpression):
        string? left = ConstantString(binaryExpressionSyntax.Left);
        string? right = ConstantString(binaryExpressionSyntax.Right);
        return left is null || right is null ? null : left + right;
      case ParenthesizedExpressionSyntax parenthesizedExpressionSyntax:
        return ConstantString(parenthesizedExpressionSyntax.Expression);
      default:
        return null;
    }
  }

  public static string? MemberName(ArgumentSyntax? argumentSyntax)
  {
    if (argumentSyntax is null)
    {
      return null;
    }

    return argumentSyntax.Expression switch
    {
      MemberAccessExpressionSyntax memberAccessExpressionSyntax => memberAccessExpressionSyntax.Name.Identifier.Text,
      IdentifierNameSyntax identifierNameSyntax => identifierNameSyntax.Identifier.Text,
      _ => ConstantString(argumentSyntax.Expression),
    };
  }

  public static string ShortTypeName(TypeSyntax typeSyntax)
  {
    ArgumentNullException.ThrowIfNull(typeSyntax);
    return typeSyntax switch
    {
      QualifiedNameSyntax qualifiedNameSyntax => ShortTypeName(qualifiedNameSyntax.Right),
      AliasQualifiedNameSyntax aliasQualifiedNameSyntax => ShortTypeName(aliasQualifiedNameSyntax.Name),
      _ => typeSyntax.ToString(),
    };
  }

  public static LambdaExpressionSyntax? Lambda(ArgumentSyntax? argumentSyntax) =>
    argumentSyntax?.Expression as LambdaExpressionSyntax;

  public static IEnumerable<ImmutableArray<ChainCall>> LambdaChains(LambdaExpressionSyntax lambdaExpressionSyntax)
  {
    ArgumentNullException.ThrowIfNull(lambdaExpressionSyntax);
    string? parameterName = lambdaExpressionSyntax switch
    {
      SimpleLambdaExpressionSyntax simpleLambdaExpressionSyntax => simpleLambdaExpressionSyntax.Parameter.Identifier.Text,
      ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters.Count: > 0 } parenthesizedLambdaExpressionSyntax =>
        parenthesizedLambdaExpressionSyntax.ParameterList.Parameters[0].Identifier.Text,
      _ => null,
    };

    IEnumerable<ExpressionSyntax> expressions = lambdaExpressionSyntax.Body switch
    {
      ExpressionSyntax expressionSyntax => [expressionSyntax],
      BlockSyntax blockSyntax => blockSyntax.Statements.Select
      (
        statementSyntax => statementSyntax switch
        {
          ExpressionStatementSyntax expressionStatementSyntax => expressionStatementSyntax.Expression,
          ReturnStatementSyntax { Expression: not null } returnStatementSyntax => returnStatementSyntax.Expression,
          _ => null,
        }
      ).OfType<ExpressionSyntax>(),
      _ => [],
    };

    foreach (ExpressionSyntax expressionSyntax in expressions)
    {
      ImmutableArray<ChainCall> chainCalls = Flatten(expressionSyntax, out ExpressionSyntax rootExpressionSyntax);
      if (chainCalls.Length > 0 && rootExpressionSyntax is IdentifierNameSyntax identifierNameSyntax && identifierNameSyntax.Identifier.Text == parameterName)
      {
        yield return chainCalls;
      }
    }
  }

  public static string Describe(ArgumentSyntax? argumentSyntax, int maxLength = 48)
  {
    if (argumentSyntax is null)
    {
      return "…";
    }

    ExpressionSyntax expressionSyntax = argumentSyntax.Expression;
    string text = expressionSyntax switch
    {
      LambdaExpressionSyntax { Body: ExpressionSyntax bodyExpressionSyntax } => bodyExpressionSyntax.ToString(),
      LambdaExpressionSyntax => "{ … }",
      _ => expressionSyntax.ToString(),
    };
    text = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    return text.Length <= maxLength ? text : string.Concat(text.AsSpan(0, maxLength - 1), "…");
  }

  private static string? LastName(ExpressionSyntax expressionSyntax) => expressionSyntax switch
  {
    IdentifierNameSyntax identifierNameSyntax => identifierNameSyntax.Identifier.Text,
    MemberAccessExpressionSyntax memberAccessExpressionSyntax => memberAccessExpressionSyntax.Name.Identifier.Text,
    GenericNameSyntax genericNameSyntax => genericNameSyntax.Identifier.Text,
    _ => null,
  };
}
