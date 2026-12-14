#region Purpose
// Syntax helpers the fake diagram readers share.
#endregion

#region Design
// A test double, not product code: it finds a `Receiver.Named(...)` call, its fluent chain and the
// first string argument by Roslyn syntax only, which is all the fixtures' models need.
#endregion

namespace TimeWarp.DevTools.Diagrams.TestProviders;

internal static class FakeSyntax
{
  public static IEnumerable<InvocationExpressionSyntax> NamedCalls(SyntaxNode rootSyntaxNode, string receiver) =>
    rootSyntaxNode.DescendantNodes()
      .OfType<InvocationExpressionSyntax>()
      .Where(invocationInvocationExpressionSyntax => invocationInvocationExpressionSyntax.Expression is MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax identifierIdentifierNameSyntax } memberMemberAccessExpressionSyntax
        && identifierIdentifierNameSyntax.Identifier.Text == receiver
        && memberMemberAccessExpressionSyntax.Name.Identifier.Text == "Named");

  public static InvocationExpressionSyntax ChainTop(InvocationExpressionSyntax namedInvocationExpressionSyntax)
  {
    InvocationExpressionSyntax topInvocationExpressionSyntax = namedInvocationExpressionSyntax;
    while (topInvocationExpressionSyntax.Parent is MemberAccessExpressionSyntax memberMemberAccessExpressionSyntax && memberMemberAccessExpressionSyntax.Expression == topInvocationExpressionSyntax && memberMemberAccessExpressionSyntax.Parent is InvocationExpressionSyntax parentInvocationExpressionSyntax)
    {
      topInvocationExpressionSyntax = parentInvocationExpressionSyntax;
    }

    return topInvocationExpressionSyntax;
  }

  public static string? ModelName(InvocationExpressionSyntax namedInvocationExpressionSyntax) =>
    namedInvocationExpressionSyntax.ArgumentList.Arguments.FirstOrDefault()?.Expression is LiteralExpressionSyntax literalLiteralExpressionSyntax && literalLiteralExpressionSyntax.IsKind(SyntaxKind.StringLiteralExpression)
      ? literalLiteralExpressionSyntax.Token.ValueText
      : null;

  public static string? MethodName(InvocationExpressionSyntax invocationInvocationExpressionSyntax) =>
    invocationInvocationExpressionSyntax.Expression is MemberAccessExpressionSyntax memberMemberAccessExpressionSyntax ? memberMemberAccessExpressionSyntax.Name.Identifier.Text : null;

  public static SyntaxToken MethodToken(InvocationExpressionSyntax invocationInvocationExpressionSyntax) =>
    invocationInvocationExpressionSyntax.Expression is MemberAccessExpressionSyntax memberMemberAccessExpressionSyntax ? memberMemberAccessExpressionSyntax.Name.Identifier : invocationInvocationExpressionSyntax.GetFirstToken();

  public static string? FirstArgumentName(InvocationExpressionSyntax invocationInvocationExpressionSyntax)
  {
    ExpressionSyntax? argumentExpressionSyntax = invocationInvocationExpressionSyntax.ArgumentList.Arguments.FirstOrDefault()?.Expression;
    return argumentExpressionSyntax switch
    {
      MemberAccessExpressionSyntax memberMemberAccessExpressionSyntax => memberMemberAccessExpressionSyntax.Name.Identifier.Text,
      IdentifierNameSyntax identifierIdentifierNameSyntax => identifierIdentifierNameSyntax.Identifier.Text,
      LiteralExpressionSyntax literalLiteralExpressionSyntax when literalLiteralExpressionSyntax.IsKind(SyntaxKind.StringLiteralExpression) => literalLiteralExpressionSyntax.Token.ValueText,
      _ => null,
    };
  }

  public static string Escape(string text) => WebUtility.HtmlEncode(text);
}
