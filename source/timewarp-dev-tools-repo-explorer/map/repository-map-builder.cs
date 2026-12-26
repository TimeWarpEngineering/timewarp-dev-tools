#region Purpose
// Turns a loaded Roslyn Solution into the RepositoryMap the page renders.
#endregion

#region Design
// Reads only the Solution, so it does not care which IRepositoryLoader found the projects.
// A multi-targeted project appears once per target framework; the first one is kept.
// Types are the named types declared in the project's documents and, since task 030, in its
// source-generated documents (Project.GetSourceGeneratedDocumentsAsync, the generators that ran in
// the compilation). One entry per type even when it is partial; the entry records every
// declaration (TypeDeclaration), handwritten documents first by path, then generated documents by
// hint name, each in syntax order. Each type goes to a slice by SliceRule.
// Existing links do not move (task 030): anchors are claimed in two passes over the whole map,
// first every type with a handwritten declaration in the order the builder met it (project, then
// document path, then syntax order, as before task 030), then the generated-only types. So a
// generated-only type never takes the bare anchor a handwritten type had. Handlers follow the same
// order, so a handwritten handler keeps its route when a generated type handles the same request.
// RouteSlugSet reserves every full-name slug. Later handwritten namesakes get -2, -3, ...
// and generated-only namesakes get -generated, -generated-2, ... (task 050).
// A generated declaration's header is the file's first comment line after the auto-generated
// marker comment that opens it (the self-closing tag, or the opening tag of the block form), the
// line a generator writes to say where the file came from. Roslyn treats a file whose leading
// comments carry that tag as generated code, so this region names it without the angle brackets. The text
// of every generated document that declares a type is kept in RepositoryMap.GeneratedSources under
// the declaration's SourceKey (project path | generated file path), because the workspace is
// disposed once the map exists and the pane shows that text read-only.
// Generators run only when the project's analyzer references resolve (the loader does not
// restore). An analyzer reference that did not resolve is reported as a map diagnostic naming the
// project file, so its missing generated code is not a silent gap.
// Routes and handlers follow RouteRule. Handlers are collected across every project before any
// route is resolved, because a contract and its handler usually sit in different projects.
// SliceRoot comes from build_property.TimeWarpSliceRoot (a CompilerVisibleProperty) when the
// project's analyzer config carries it, else {RootNamespace}.Features. SliceRootMatched is read off
// the slices SliceRule produced: any slice that is not Outside. It is never set without one (task 026).
// Scan at most four projects at once to bound concurrent Roslyn compilations (task 069).
// Each scan owns its array slot and generated sources. Merge in path order so completion order
// cannot affect diagnostics, anchors, slugs or handler selection. Only progress reports serialize.
// Progress (task 024): MappingProjects reports 0 of N before the first project and n of N after each
// project is compiled and scanned, so N of N is the stage's completion. Reading the generated
// documents is part of a project's scan: the generators already ran in its compilation, so it costs
// little (about 60 ms over timewarp-architecture's 1,176 generated documents, task 030).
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
        .Select(grouping => grouping.First())
        .OrderBy(project => RelativePath(repositoryRoot, project.FilePath ?? project.Name), StringComparer.Ordinal),
    ];

    ProjectScan[] projectScans = new ProjectScan[projects.Length];
    Dictionary<string, string> generatedSources = new(StringComparer.Ordinal);
    ImmutableArray<string>.Builder diagnosticsBuilder = ImmutableArray.CreateBuilder<string>();
    diagnosticsBuilder.AddRange(repositoryLoad.Diagnostics);
    progress?.Report(new RepositoryLoadProgress(RepositoryLoadStage.MappingProjects, 0, projects.Length));
    int completed = 0;
    Lock progressLock = new();
    ParallelOptions parallelOptions = new() { MaxDegreeOfParallelism = Math.Min(4, Environment.ProcessorCount), CancellationToken = cancellationToken };
    await Parallel.ForEachAsync(Enumerable.Range(0, projects.Length), parallelOptions, async (index, scanCancellationToken) =>
    {
      projectScans[index] = await ScanProjectAsync(repositoryRoot, projects[index], scanCancellationToken).ConfigureAwait(false);
      lock (progressLock)
      {
        completed++;
        progress?.Report(new RepositoryLoadProgress(RepositoryLoadStage.MappingProjects, completed, projects.Length));
      }
    }).ConfigureAwait(false);

    for (int index = 0; index < projects.Length; index++)
    {
      diagnosticsBuilder.AddRange(UnresolvedAnalyzerDiagnostics(projects[index]));
      foreach ((string key, string text) in projectScans[index].GeneratedSources)
      {
        generatedSources[key] = text;
      }
    }

    TypeEntry[] typeEntries =
    [
      .. projectScans.SelectMany(projectScan => projectScan.TypeEntries).Where(typeEntry => typeEntry.HasHandwrittenDeclaration),
      .. projectScans.SelectMany(projectScan => projectScan.TypeEntries).Where(typeEntry => !typeEntry.HasHandwrittenDeclaration),
    ];
    AnchorSet anchorSet = new();
    RouteSlugSet routeSlugSet = new(typeEntries.Select(typeEntry => typeEntry.FullName));
    Dictionary<string, TypeMap> handlers = new(StringComparer.Ordinal);
    foreach (TypeEntry typeEntry in typeEntries)
    {
      typeEntry.TypeMap = new TypeMap(typeEntry.FullName, typeEntry.Name, typeEntry.Kind, [.. typeEntry.Declarations], anchorSet.Claim(typeEntry.FullName))
      {
        RouteSlug = routeSlugSet.Claim(typeEntry.FullName, typeEntry.HasHandwrittenDeclaration),
      };
      foreach (string handledRequestKey in typeEntry.HandledRequestKeys)
      {
        handlers.TryAdd(handledRequestKey, typeEntry.TypeMap);
      }
    }

    ImmutableArray<ProjectMap> projectMaps = [.. projectScans.Select(projectScan => ProjectMapOf(projectScan, handlers))];
    return new RepositoryMap(repositoryRoot, RelativePath(repositoryRoot, repositoryLoad.Source ?? repositoryRoot), TimeSpan.Zero, projectMaps, diagnosticsBuilder.ToImmutable())
    {
      GeneratedSources = generatedSources.ToImmutableDictionary(StringComparer.Ordinal),
    };
  }

  public static string? GeneratedHeader(string text)
  {
    ArgumentNullException.ThrowIfNull(text);
    bool opened = false;
    foreach (string rawLine in text.Split('\n'))
    {
      string line = rawLine.Trim();
      if (!opened)
      {
        if (line.Length == 0)
        {
          continue;
        }

        if (!IsAutoGeneratedMarker(line))
        {
          return null;
        }

        opened = true;
        continue;
      }

      if (!line.StartsWith("//", StringComparison.Ordinal))
      {
        return null;
      }

      string comment = line.TrimStart('/').Trim();
      if (comment.Length > 0 && !comment.StartsWith('<'))
      {
        return comment;
      }
    }

    return null;
  }

  private static bool IsAutoGeneratedMarker(string line) =>
    line.StartsWith("//", StringComparison.Ordinal)
    && line.TrimStart('/').Trim() is "<auto-generated/>" or "<auto-generated />" or "<auto-generated>";

  private static IEnumerable<string> UnresolvedAnalyzerDiagnostics(Project project) =>
    project.AnalyzerReferences
      .OfType<Microsoft.CodeAnalysis.Diagnostics.UnresolvedAnalyzerReference>()
      .Select(unresolvedAnalyzerReference => $"Analyzer reference {unresolvedAnalyzerReference.Display} of {project.FilePath ?? project.Name} did not resolve, so its source generators did not run and their code is not on the map.");

  private static ProjectMap ProjectMapOf(ProjectScan projectScan, Dictionary<string, TypeMap> handlers)
  {
    ImmutableArray<SliceMap> slices =
    [
      .. projectScan.TypeEntries
        .Select(typeEntry => (TypeMap: typeEntry.TypeMap!, Slice: SliceRule.Assign(typeEntry.Namespace, projectScan.SliceRoot)))
        .GroupBy(entry => entry.Slice)
        .OrderBy(grouping => grouping.Key.Tier)
        .ThenBy(grouping => grouping.Key.Id, StringComparer.Ordinal)
        .Select
        (
          grouping => new SliceMap
          (
            grouping.Key.Id,
            grouping.Key.Tier,
            [.. grouping.Select(entry => entry.TypeMap).OrderBy(typeMap => typeMap.FullName, StringComparer.Ordinal)]
          )
        ),
    ];

    return new ProjectMap
    (
      projectScan.Name,
      projectScan.RelativePath,
      projectScan.SliceRoot,
      slices.Any(sliceMap => sliceMap.SliceTier != SliceTier.Outside),
      slices,
      [
        .. projectScan.TypeEntries
          .SelectMany(typeEntry => typeEntry.Routes.Select(pendingRoute => new RouteMap(pendingRoute.Verb, pendingRoute.Template, typeEntry.TypeMap!, handlers.GetValueOrDefault(pendingRoute.RequestKey))))
          .OrderBy(routeMap => routeMap.Template, StringComparer.Ordinal)
          .ThenBy(routeMap => routeMap.Verb, StringComparer.Ordinal),
      ],
      projectScan.TestProjectVerdict
    );
  }

  private static async Task<ProjectScan> ScanProjectAsync
  (
    string repositoryRoot,
    Project project,
    CancellationToken cancellationToken
  )
  {
    Dictionary<string, string> generatedSources = new(StringComparer.Ordinal);
    string sliceRoot = SliceRootOf(project);
    string projectName = Path.GetFileNameWithoutExtension(project.FilePath) ?? project.Name;
    string relativeProjectPath = RelativePath(repositoryRoot, project.FilePath ?? project.Name);
    ImmutableArray<string> frameworks = TestProjectRule.FrameworksOf
    (
      project.MetadataReferences.OfType<PortableExecutableReference>()
        .Select(portableExecutableReference => portableExecutableReference.FilePath)
        .OfType<string>()
    );
    TestProjectVerdict testProjectVerdict = TestProjectRule.Classify(relativeProjectPath, projectName, frameworks);
    Compilation? compilation = await project.GetCompilationAsync(cancellationToken).ConfigureAwait(false);
    if (compilation is null)
    {
      return new ProjectScan(projectName, relativeProjectPath, sliceRoot, testProjectVerdict, [], generatedSources);
    }

    Dictionary<INamedTypeSymbol, TypeEntry> typeEntryBySymbol = new(SymbolEqualityComparer.Default);
    List<TypeEntry> typeEntries = [];
    foreach (Document document in project.Documents.OrderBy(document => document.FilePath, StringComparer.Ordinal))
    {
      SyntaxTree? syntaxTree = await document.GetSyntaxTreeAsync(cancellationToken).ConfigureAwait(false);
      if (syntaxTree is null)
      {
        continue;
      }

      string path = RelativePath(repositoryRoot, syntaxTree.FilePath);
      foreach ((INamedTypeSymbol namedTypeSymbol, int line) in await DeclarationsAsync(compilation, syntaxTree, cancellationToken).ConfigureAwait(false))
      {
        EntryOf(namedTypeSymbol, compilation, typeEntryBySymbol, typeEntries, cancellationToken).Declarations.Add(new TypeDeclaration(path, line, Generated: false));
      }
    }

    IEnumerable<SourceGeneratedDocument> sourceGeneratedDocuments = await project.GetSourceGeneratedDocumentsAsync(cancellationToken).ConfigureAwait(false);
    foreach (SourceGeneratedDocument sourceGeneratedDocument in sourceGeneratedDocuments.OrderBy(sourceGeneratedDocument => sourceGeneratedDocument.HintName, StringComparer.Ordinal).ThenBy(sourceGeneratedDocument => sourceGeneratedDocument.FilePath, StringComparer.Ordinal))
    {
      SyntaxTree? syntaxTree = await sourceGeneratedDocument.GetSyntaxTreeAsync(cancellationToken).ConfigureAwait(false);
      if (syntaxTree is null)
      {
        continue;
      }

      ImmutableArray<(INamedTypeSymbol NamedTypeSymbol, int Line)> declarations = await DeclarationsAsync(compilation, syntaxTree, cancellationToken).ConfigureAwait(false);
      if (declarations.IsEmpty)
      {
        continue;
      }

      string text = (await sourceGeneratedDocument.GetTextAsync(cancellationToken).ConfigureAwait(false)).ToString();
      string sourceKey = relativeProjectPath + "|" + RelativePath(repositoryRoot, sourceGeneratedDocument.FilePath ?? sourceGeneratedDocument.HintName);
      string? header = GeneratedHeader(text);
      generatedSources[sourceKey] = text;
      foreach ((INamedTypeSymbol namedTypeSymbol, int line) in declarations)
      {
        EntryOf(namedTypeSymbol, compilation, typeEntryBySymbol, typeEntries, cancellationToken)
          .Declarations.Add(new TypeDeclaration(sourceGeneratedDocument.HintName, line, Generated: true, header, sourceKey));
      }
    }

    return new ProjectScan(projectName, relativeProjectPath, sliceRoot, testProjectVerdict, typeEntries, generatedSources);
  }

  private static async Task<ImmutableArray<(INamedTypeSymbol NamedTypeSymbol, int Line)>> DeclarationsAsync(Compilation compilation, SyntaxTree syntaxTree, CancellationToken cancellationToken)
  {
    SemanticModel semanticModel = compilation.GetSemanticModel(syntaxTree);
    SyntaxNode rootSyntaxNode = await syntaxTree.GetRootAsync(cancellationToken).ConfigureAwait(false);
    ImmutableArray<(INamedTypeSymbol NamedTypeSymbol, int Line)>.Builder declarationsBuilder = ImmutableArray.CreateBuilder<(INamedTypeSymbol NamedTypeSymbol, int Line)>();
    IEnumerable<SyntaxNode> declarationSyntaxNodes = rootSyntaxNode
      .DescendantNodes(syntaxNode => syntaxNode is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax or TypeDeclarationSyntax)
      .Where(syntaxNode => syntaxNode is (BaseTypeDeclarationSyntax and not ExtensionBlockDeclarationSyntax) or DelegateDeclarationSyntax);
    foreach (SyntaxNode declarationSyntaxNode in declarationSyntaxNodes)
    {
      if (semanticModel.GetDeclaredSymbol(declarationSyntaxNode, cancellationToken) is INamedTypeSymbol namedTypeSymbol)
      {
        declarationsBuilder.Add((namedTypeSymbol, declarationSyntaxNode.GetLocation().GetLineSpan().StartLinePosition.Line + 1));
      }
    }

    return declarationsBuilder.ToImmutable();
  }

  private static TypeEntry EntryOf
  (
    INamedTypeSymbol namedTypeSymbol,
    Compilation compilation,
    Dictionary<INamedTypeSymbol, TypeEntry> typeEntryBySymbol,
    List<TypeEntry> typeEntries,
    CancellationToken cancellationToken
  )
  {
    if (typeEntryBySymbol.TryGetValue(namedTypeSymbol, out TypeEntry? existingTypeEntry))
    {
      return existingTypeEntry;
    }

    string fullName = namedTypeSymbol.ToDisplayString(RouteRule.FullNameSymbolDisplayFormat);
    TypeEntry typeEntry = new
    (
      fullName,
      namedTypeSymbol.ToDisplayString(RouteRule.ShortNameSymbolDisplayFormat),
      KindOf(namedTypeSymbol),
      namedTypeSymbol.ContainingNamespace is { IsGlobalNamespace: false } containingNamespaceSymbol ? containingNamespaceSymbol.ToDisplayString() : null
    );
    typeEntry.HandledRequestKeys.AddRange(RouteRule.HandledRequests(namedTypeSymbol).Select(RouteRule.RequestKey));
    foreach (AttributeData attributeData in namedTypeSymbol.GetAttributes().Where(RouteRule.IsRouteAttribute))
    {
      if (RouteRule.ReadRoute(attributeData, compilation, cancellationToken) is (string verb, string template))
      {
        typeEntry.Routes.Add(new PendingRoute(verb, template, RouteRule.RequestKey(namedTypeSymbol)));
      }
    }

    typeEntryBySymbol.Add(namedTypeSymbol, typeEntry);
    typeEntries.Add(typeEntry);
    return typeEntry;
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

  private sealed record PendingRoute(string Verb, string Template, string RequestKey);

  private sealed record ProjectScan(string Name, string RelativePath, string SliceRoot, TestProjectVerdict TestProjectVerdict, List<TypeEntry> TypeEntries, Dictionary<string, string> GeneratedSources);

  private sealed class TypeEntry(string fullName, string name, string kind, string? @namespace)
  {
    public string FullName { get; } = fullName;

    public string Name { get; } = name;

    public string Kind { get; } = kind;

    public string? Namespace { get; } = @namespace;

    public List<TypeDeclaration> Declarations { get; } = [];

    public List<string> HandledRequestKeys { get; } = [];

    public List<PendingRoute> Routes { get; } = [];

    public TypeMap? TypeMap { get; set; }

    public bool HasHandwrittenDeclaration => Declarations.Exists(typeDeclaration => !typeDeclaration.Generated);
  }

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

  private sealed class RouteSlugSet(IEnumerable<string> fullNames)
  {
    private readonly HashSet<string> FullNameSlugs = [.. fullNames.Select(NodeRoute.Slug)];

    private readonly HashSet<string> Claimed = new(StringComparer.Ordinal);

    public string? Claim(string fullName, bool hasHandwrittenDeclaration)
    {
      string slug = NodeRoute.Slug(fullName);
      if (Claimed.Add(slug))
      {
        return null;
      }

      string stem = hasHandwrittenDeclaration ? slug : slug + "-generated";
      string candidate = stem;
      for (int suffix = 2; FullNameSlugs.Contains(candidate) || !Claimed.Add(candidate); suffix++)
      {
        candidate = stem + "-" + suffix.ToString(CultureInfo.InvariantCulture);
      }

      return candidate;
    }
  }
}
