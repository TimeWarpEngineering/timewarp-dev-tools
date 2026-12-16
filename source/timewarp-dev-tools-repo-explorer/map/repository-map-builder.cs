#region Purpose
// Turns a loaded Roslyn Solution into the RepositoryMap the page renders.
#endregion

#region Design
// Reads only the Solution, so it does not care which IRepositoryLoader found the projects.
// A multi-targeted project appears once per target framework; the first one is kept.
// Types are the named types declared in the project's own documents (not generated sources),
// one entry per type even when it is partial. Each type goes to a slice by SliceRule.
// Routes and handlers follow RouteRule. Handlers are collected across every project before any
// route is resolved, because a contract and its handler usually sit in different projects.
// SliceRoot comes from build_property.TimeWarpSliceRoot (a CompilerVisibleProperty) when the
// project's analyzer config carries it, else {RootNamespace}.Features. SliceRootMatched is read off
// the slices SliceRule produced: any slice that is not Outside. It is never set without one (task 026).
// Progress (task 024): MappingProjects reports 0 of N before the first project and n of N after each
// project is compiled and scanned, so N of N is the stage's completion.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Map;

public static class RepositoryMapBuilder
{
  public const string SliceRootProperty = "build_property.TimeWarpSliceRoot";

  public static async Task<RepositoryMap> BuildAsync
  (
    string repositoryRoot,
    RepositoryLoad repositoryLoad,
    IProgress<RepositoryLoadProgress>? progress,
    CancellationToken cancellationToken
  )
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(repositoryRoot);
    ArgumentNullException.ThrowIfNull(repositoryLoad);
    Solution solution = repositoryLoad.Solution ?? throw new ArgumentException("The load has no solution.", nameof(repositoryLoad));

    Project[] projects =
    [
      .. solution.Projects
        .Where(project => project.Language == LanguageNames.CSharp)
        .GroupBy(project => project.FilePath ?? project.Name, StringComparer.Ordinal)
        .Select(group => group.First())
        .OrderBy(project => RelativePath(repositoryRoot, project.FilePath ?? project.Name), StringComparer.Ordinal),
    ];

    AnchorSet anchorSet = new();
    Dictionary<string, TypeMap> handlers = new(StringComparer.Ordinal);
    List<ProjectScan> projectScans = [];
    progress?.Report(new RepositoryLoadProgress(RepositoryLoadStage.MappingProjects, 0, projects.Length));
    foreach (Project project in projects)
    {
      cancellationToken.ThrowIfCancellationRequested();
      projectScans.Add(await ScanProjectAsync(repositoryRoot, project, anchorSet, handlers, cancellationToken).ConfigureAwait(false));
      progress?.Report(new RepositoryLoadProgress(RepositoryLoadStage.MappingProjects, projectScans.Count, projects.Length));
    }

    ImmutableArray<ProjectMap> projectMaps =
    [
      .. projectScans.Select
      (
        projectScan => new ProjectMap
        (
          projectScan.Name,
          projectScan.RelativePath,
          projectScan.SliceRoot,
          projectScan.Slices.Any(sliceMap => sliceMap.SliceTier != SliceTier.Outside),
          projectScan.Slices,
          [
            .. projectScan.Routes
              .Select(pendingRoute => new RouteMap(pendingRoute.Verb, pendingRoute.Template, pendingRoute.RequestTypeMap, handlers.GetValueOrDefault(pendingRoute.RequestKey)))
              .OrderBy(routeMap => routeMap.Template, StringComparer.Ordinal)
              .ThenBy(routeMap => routeMap.Verb, StringComparer.Ordinal),
          ]
        )
      ),
    ];

    return new RepositoryMap(repositoryRoot, RelativePath(repositoryRoot, repositoryLoad.Source ?? repositoryRoot), TimeSpan.Zero, projectMaps, repositoryLoad.Diagnostics);
  }

  private static async Task<ProjectScan> ScanProjectAsync
  (
    string repositoryRoot,
    Project project,
    AnchorSet anchorSet,
    Dictionary<string, TypeMap> handlers,
    CancellationToken cancellationToken
  )
  {
    string sliceRoot = SliceRootOf(project);
    string relativeProjectPath = RelativePath(repositoryRoot, project.FilePath ?? project.Name);
    Compilation? compilation = await project.GetCompilationAsync(cancellationToken).ConfigureAwait(false);
    if (compilation is null)
    {
      return new ProjectScan(project.Name, relativeProjectPath, sliceRoot, [], []);
    }

    HashSet<INamedTypeSymbol> seen = new(SymbolEqualityComparer.Default);
    List<(TypeMap TypeMap, string? Namespace)> typeEntries = [];
    List<PendingRoute> routes = [];
    foreach (Document document in project.Documents.OrderBy(document => document.FilePath, StringComparer.Ordinal))
    {
      SyntaxTree? syntaxTree = await document.GetSyntaxTreeAsync(cancellationToken).ConfigureAwait(false);
      if (syntaxTree is null)
      {
        continue;
      }

      SemanticModel semanticModel = compilation.GetSemanticModel(syntaxTree);
      SyntaxNode rootSyntaxNode = await syntaxTree.GetRootAsync(cancellationToken).ConfigureAwait(false);
      IEnumerable<SyntaxNode> declarationSyntaxNodes = rootSyntaxNode
        .DescendantNodes(node => node is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax or TypeDeclarationSyntax)
        .Where(node => node is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax);

      foreach (SyntaxNode declarationSyntaxNode in declarationSyntaxNodes)
      {
        if (semanticModel.GetDeclaredSymbol(declarationSyntaxNode, cancellationToken) is not INamedTypeSymbol namedTypeSymbol || !seen.Add(namedTypeSymbol))
        {
          continue;
        }

        int line = declarationSyntaxNode.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
        string fullName = namedTypeSymbol.ToDisplayString(RouteRule.FullNameSymbolDisplayFormat);
        TypeMap typeMap = new
        (
          fullName,
          namedTypeSymbol.ToDisplayString(RouteRule.ShortNameSymbolDisplayFormat),
          KindOf(namedTypeSymbol),
          RelativePath(repositoryRoot, syntaxTree.FilePath) + ":" + line.ToString(CultureInfo.InvariantCulture),
          anchorSet.Claim(fullName)
        );
        string? typeNamespace = namedTypeSymbol.ContainingNamespace is { IsGlobalNamespace: false } containingNamespaceSymbol ? containingNamespaceSymbol.ToDisplayString() : null;
        typeEntries.Add((typeMap, typeNamespace));

        foreach (INamedTypeSymbol requestNamedTypeSymbol in RouteRule.HandledRequests(namedTypeSymbol))
        {
          handlers.TryAdd(RouteRule.RequestKey(requestNamedTypeSymbol), typeMap);
        }

        foreach (AttributeData attributeData in namedTypeSymbol.GetAttributes().Where(RouteRule.IsRouteAttribute))
        {
          if (RouteRule.ReadRoute(attributeData, compilation, cancellationToken) is (string verb, string template))
          {
            routes.Add(new PendingRoute(verb, template, typeMap, RouteRule.RequestKey(namedTypeSymbol)));
          }
        }
      }
    }

    ImmutableArray<SliceMap> slices =
    [
      .. typeEntries
        .Select(typeEntry => (typeEntry.TypeMap, Slice: SliceRule.Assign(typeEntry.Namespace, sliceRoot)))
        .GroupBy(entry => entry.Slice)
        .OrderBy(group => group.Key.Tier)
        .ThenBy(group => group.Key.Id, StringComparer.Ordinal)
        .Select
        (
          group => new SliceMap
          (
            group.Key.Id,
            group.Key.Tier,
            [.. group.Select(entry => entry.TypeMap).OrderBy(typeMap => typeMap.FullName, StringComparer.Ordinal)]
          )
        ),
    ];

    return new ProjectScan(project.Name, relativeProjectPath, sliceRoot, slices, routes);
  }

  private static string SliceRootOf(Project project)
  {
    if (project.AnalyzerOptions.AnalyzerConfigOptionsProvider.GlobalOptions.TryGetValue(SliceRootProperty, out string? sliceRoot)
      && !string.IsNullOrWhiteSpace(sliceRoot))
    {
      return sliceRoot.Trim();
    }

    return SliceRule.DefaultSliceRoot(project.DefaultNamespace);
  }

  private static string KindOf(INamedTypeSymbol namedTypeSymbol) => namedTypeSymbol.TypeKind switch
  {
    TypeKind.Class when namedTypeSymbol.IsRecord => "record",
    TypeKind.Struct when namedTypeSymbol.IsRecord => "record struct",
    TypeKind.Class => "class",
    TypeKind.Struct => "struct",
    TypeKind.Interface => "interface",
    TypeKind.Enum => "enum",
    TypeKind.Delegate => "delegate",
    _ => namedTypeSymbol.TypeKind.ToString().ToLowerInvariant(),
  };

  public static string RelativePath(string repositoryRoot, string path) =>
    Path.IsPathRooted(path) ? Path.GetRelativePath(repositoryRoot, path).Replace('\\', '/') : path;

  private sealed record PendingRoute(string Verb, string Template, TypeMap RequestTypeMap, string RequestKey);

  private sealed record ProjectScan(string Name, string RelativePath, string SliceRoot, ImmutableArray<SliceMap> Slices, List<PendingRoute> Routes);

  private sealed class AnchorSet
  {
    private readonly HashSet<string> Claimed = new(StringComparer.Ordinal);

    public string Claim(string fullName)
    {
      StringBuilder stringBuilder = new("type-");
      foreach (char character in fullName)
      {
        stringBuilder.Append(char.IsAsciiLetterOrDigit(character) ? char.ToLowerInvariant(character) : '-');
      }

      string anchor = stringBuilder.ToString();
      string candidate = anchor;
      for (int suffix = 2; !Claimed.Add(candidate); suffix++)
      {
        candidate = anchor + "-" + suffix.ToString(CultureInfo.InvariantCulture);
      }

      return candidate;
    }
  }
}
