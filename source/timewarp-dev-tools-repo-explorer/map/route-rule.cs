#region Purpose
// The rules that find an endpoint route and the Mediator handler that serves it.
#endregion

#region Design
// Route: a type carrying [ApiRoute("api/...", HttpVerb.X)] (tw-web-api-contracts). The attribute
// is matched by name, ApiRoute or ApiRouteAttribute, so a route is found even when the contracts
// generator that emits the attribute did not run in the workspace. The template is the first
// argument's constantOptional value and the verb is the second argument's member name.
// Handler: a type that implements IRequestHandler<TRequest, TResponse> (TimeWarp.Mediator). Its
// TRequest is the route's request type. Request keys pair the assembly name with the fully
// qualified type name, because a handler often lives in a different project from its contract.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Map;

public static class RouteRule
{
  public const string RouteAttributeName = "ApiRoute";

  public const string HandlerInterfaceName = "IRequestHandler";

  public static readonly SymbolDisplayFormat FullNameSymbolDisplayFormat = new
  (
    typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces,
    genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters
  );

  public static readonly SymbolDisplayFormat ShortNameSymbolDisplayFormat = new
  (
    typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypes,
    genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters
  );

  public static bool IsRouteAttribute(AttributeData attributeData)
  {
    ArgumentNullException.ThrowIfNull(attributeData);
    string? name = attributeData.AttributeClass?.Name;
    return name is RouteAttributeName or RouteAttributeName + "Attribute";
  }

  public static string RequestKey(INamedTypeSymbol requestNamedTypeSymbol)
  {
    ArgumentNullException.ThrowIfNull(requestNamedTypeSymbol);
    return (requestNamedTypeSymbol.ContainingAssembly?.Name ?? "") + "|" + requestNamedTypeSymbol.OriginalDefinition.ToDisplayString(FullNameSymbolDisplayFormat);
  }

  public static IEnumerable<INamedTypeSymbol> HandledRequests(INamedTypeSymbol namedTypeSymbol)
  {
    ArgumentNullException.ThrowIfNull(namedTypeSymbol);
    if (namedTypeSymbol.TypeKind is not (TypeKind.Class or TypeKind.Struct) || namedTypeSymbol.IsAbstract)
    {
      return [];
    }

    return namedTypeSymbol.AllInterfaces
      .Where(interfaceNamedTypeSymbol => interfaceNamedTypeSymbol.Name == HandlerInterfaceName && interfaceNamedTypeSymbol.TypeArguments.Length >= 1)
      .Select(interfaceNamedTypeSymbol => interfaceNamedTypeSymbol.TypeArguments[0])
      .OfType<INamedTypeSymbol>()
      .Where(requestNamedTypeSymbol => requestNamedTypeSymbol.TypeKind != TypeKind.Error);
  }

  public static (string Verb, string Template)? ReadRoute(AttributeData attributeData, Compilation compilation, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(attributeData);
    ArgumentNullException.ThrowIfNull(compilation);
    if (attributeData.ApplicationSyntaxReference?.GetSyntax(cancellationToken) is not AttributeSyntax attributeSyntax
      || attributeSyntax.ArgumentList is null
      || attributeSyntax.ArgumentList.Arguments.Count == 0)
    {
      return null;
    }

    SemanticModel semanticModel = compilation.GetSemanticModel(attributeSyntax.SyntaxTree);
    ExpressionSyntax templateExpressionSyntax = attributeSyntax.ArgumentList.Arguments[0].Expression;
    Optional<object?> constantOptional = semanticModel.GetConstantValue(templateExpressionSyntax, cancellationToken);
    string template = constantOptional.HasValue && constantOptional.Value is string text
      ? text
      : templateExpressionSyntax is LiteralExpressionSyntax literalExpressionSyntax ? literalExpressionSyntax.Token.ValueText : templateExpressionSyntax.ToString();

    string verb = "";
    if (attributeSyntax.ArgumentList.Arguments.Count > 1)
    {
      ExpressionSyntax verbExpressionSyntax = attributeSyntax.ArgumentList.Arguments[1].Expression;
      verb = verbExpressionSyntax is MemberAccessExpressionSyntax memberAccessExpressionSyntax ? memberAccessExpressionSyntax.Name.Identifier.ValueText : verbExpressionSyntax.ToString();
    }

    return (verb.ToUpperInvariant(), template);
  }
}
