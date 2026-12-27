#region Purpose
// Builds a repository's diagram catalog, and rebuilds the part of it a changed file touches.
#endregion

#region Design
// Materialize here because an iterator can fail after yielding a reading.
// Expand once against the original snapshot. Two changed inputs can share a model.
// BuildAsync loads the root .slnx through the Repo Explorer's IRepositoryLoader (MSBuildWorkspace,
// design-time only), takes the solution's C# documents and project files, and releases its
// lease. Only projects with a matching marker need a compilation. The catalog keeps their immutable
// snapshots, never the workspace, so RereadChanges can update edited trees without another load.
// Linked files are read once in the first owning project. Each ISolutionDiagramReader is
// read once from the same .slnx (ReadSolution). The builder knows no diagram kind: every reader is a
// provider's registration, and with none registered the catalog is empty.
// RereadChanges applies all changes before reading models. It updates referenced compilations first,
// sharing the result across dependents. Empty trees preserve ownership across delete and restore.
// Changed files, models that declared a changed dependency and existing models in affected projects
// are read once per batch. An entry whose
// new reading has no drawing keeps its previous one (DiagramEntry.KeepDrawingOf). A model whose
// chain no longer parses, so no reader finds it, stays in the catalog, stale, under the file's
// syntax errors. Reread parses the file even when no reader's Marker is left in it (an edit of the
// Named line itself), and a read that throws (an editor still holding the file) is an error that
// keeps the file's models stale too. A model is removed only when its file is deleted, or the file
// is read, parses, and no longer holds it. A re-read model keeps the id of
// the entry it replaces (the same id, or the file's only model of that kind, renamed), so the page
// keeps it selected. Live files must sit under a project folder listed in DiagramCatalog.ProjectPaths.
// RereadSolution redraws solution diagrams using those paths. Membership changes require BuildAsync.
// A file under bin, obj, or a folder starting with a dot is not a model file.
#endregion

namespace TimeWarp.DevTools.Diagrams.Catalog;

public sealed class DiagramCatalogBuilder
{
  private static readonly DiagramKind ReaderErrorDiagramKind = new("reader-error", "Reader errors", int.MaxValue);

  private readonly IRepositoryLoader RepositoryLoader;
  private readonly RepositoryLoadOwner? RepositoryLoadOwner;
  private readonly IDiagramModelReader[] DiagramModelReaders;
  private readonly ISolutionDiagramReader[] SolutionDiagramReaders;

  public DiagramCatalogBuilder
  (
    IRepositoryLoader repositoryLoader,
    IEnumerable<IDiagramModelReader> diagramModelReaders,
    IEnumerable<ISolutionDiagramReader> solutionDiagramReaders
  )
    : this(repositoryLoader, diagramModelReaders, solutionDiagramReaders, null)
  {
  }

  public DiagramCatalogBuilder
  (
    IRepositoryLoader repositoryLoader,
    IEnumerable<IDiagramModelReader> diagramModelReaders,
    IEnumerable<ISolutionDiagramReader> solutionDiagramReaders,
    RepositoryLoadOwner? repositoryLoadOwner
  )
  {
    RepositoryLoadOwner = repositoryLoadOwner;
    RepositoryLoader = repositoryLoader ?? throw new ArgumentNullException(nameof(repositoryLoader));
    ArgumentNullException.ThrowIfNull(diagramModelReaders);
    ArgumentNullException.ThrowIfNull(solutionDiagramReaders);
    DiagramModelReaders = [.. diagramModelReaders];
    SolutionDiagramReaders = [.. solutionDiagramReaders];
  }

  internal IRepositoryLoader Begin(bool replace) => RepositoryLoadOwner?.Begin(replace) ?? RepositoryLoader;

  public Task<DiagramCatalogResult> BuildAsync(string repositoryRoot, long version, CancellationToken cancellationToken) =>
    BuildAsync(repositoryRoot, version, RepositoryLoader, cancellationToken);

  internal async Task<DiagramCatalogResult> BuildAsync(string repositoryRoot, long version, IRepositoryLoader repositoryLoader, CancellationToken cancellationToken)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(repositoryRoot);
    Stopwatch stopwatch = Stopwatch.StartNew();
    using RepositoryLoad repositoryLoad = await repositoryLoader.LoadAsync(repositoryRoot, cancellationToken).ConfigureAwait(false);
    if (repositoryLoad.Solution is not Solution solution || repositoryLoad.Source is not string solutionPath)
    {
      return DiagramCatalogResult.FromMessage(repositoryRoot, repositoryLoad.Message ?? $"Nothing to load at {repositoryRoot}.");
    }

    string[] projectPaths = [.. solution.Projects.Select(project => project.FilePath).OfType<string>().Distinct(StringComparer.Ordinal)];
    IEnumerable<Document> documents = solution.Projects
      .SelectMany(project => project.Documents)
      .Where(document => document.FilePath is string path && IsModelFile(repositoryRoot, path))
      .DistinctBy(document => document.FilePath, StringComparer.Ordinal)
      .OrderBy(document => document.FilePath, StringComparer.Ordinal);

    Dictionary<ProjectId, Compilation> compilations = [];
    List<DiagramEntry> diagramEntries = [.. ReadSolution(repositoryRoot, solutionPath, projectPaths, [])];
    foreach (Document document in documents)
    {
      cancellationToken.ThrowIfCancellationRequested();
      string filePath = document.FilePath!;
      string relativePath = DiagramReferences.RelativePath(repositoryRoot, filePath);
      if (ReadFile(repositoryRoot, filePath).Text is not string text || !HasMarker(text))
      {
        continue;
      }

      Project project = document.Project;
      if (!compilations.TryGetValue(project.Id, out Compilation? compilation))
      {
        compilation = await project.GetCompilationAsync(cancellationToken).ConfigureAwait(false);
      }

      SourceFile sourceFile;
      if (compilation is not null && await document.GetSyntaxTreeAsync(cancellationToken).ConfigureAwait(false) is SyntaxTree syntaxTree)
      {
        compilation = ReplaceText(compilation, syntaxTree, text, out SyntaxTree currentSyntaxTree);
        compilations[project.Id] = compilation;
        sourceFile = new SourceFile(relativePath, text, currentSyntaxTree, compilation);
      }
      else
      {
        sourceFile = new SourceFile(filePath, relativePath, text);
      }

      diagramEntries.AddRange(ReadModels(repositoryRoot, sourceFile, []));
    }

    stopwatch.Stop();
    DiagramCatalog diagramCatalog = new(repositoryRoot, solutionPath, [.. diagramEntries], repositoryLoad.Diagnostics, stopwatch.Elapsed, version)
    {
      Compilations = [.. compilations.Values],
      ProjectPaths = [.. projectPaths],
    };
    return new DiagramCatalogResult(repositoryRoot, null, diagramCatalog);
  }

  public DiagramCatalog Reread(DiagramCatalog diagramCatalog, string filePath, long version) =>
    RereadBatch(diagramCatalog, [filePath], version);

  public DiagramCatalog RereadBatch(DiagramCatalog diagramCatalog, IEnumerable<string> filePaths, long version)
  {
    ArgumentNullException.ThrowIfNull(diagramCatalog);
    ArgumentNullException.ThrowIfNull(filePaths);
    HashSet<string> paths = new(StringComparer.Ordinal);
    foreach (string filePath in filePaths)
    {
      ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
      paths.Add(Path.GetFullPath(filePath));
    }

    return RereadChanges(diagramCatalog, paths, false, version);
  }

  internal DiagramCatalog RereadChanges(DiagramCatalog diagramCatalog, HashSet<string> paths, bool solution, long version)
  {
    string repositoryRoot = diagramCatalog.RepositoryRoot;
    Dictionary<string, FileRead> files = paths.Where(path => IsModelFile(repositoryRoot, path))
      .ToDictionary(path => path, path => ReadFile(repositoryRoot, path), StringComparer.Ordinal);
    Dictionary<Compilation, Compilation> updates = [];
    ImmutableArray<Compilation> compilations = [.. diagramCatalog.Compilations.Select(compilation => UpdateCompilation(compilation, files, updates))];

    HashSet<string> models = new(paths.Where(path => IsLiveModelFile(diagramCatalog, path)), StringComparer.Ordinal);
    foreach (DiagramEntry diagramEntry in diagramCatalog.Entries)
    {
      if (diagramEntry.DependencyPaths.Any(paths.Contains))
      {
        if (diagramEntry.IsSolutionDiagram)
        {
          solution = true;
        }
        else if (diagramEntry.FilePath is string modelPath)
        {
          models.Add(modelPath);
        }
      }
    }

    HashSet<string> knownModels = new(diagramCatalog.Entries.Where(diagramEntry => !diagramEntry.IsSolutionDiagram).Select(diagramEntry => diagramEntry.FilePath).OfType<string>(), StringComparer.Ordinal);
    foreach (Compilation compilation in compilations.Except(diagramCatalog.Compilations))
    {
      models.UnionWith(compilation.SyntaxTrees.Select(syntaxTree => syntaxTree.FilePath).Where(knownModels.Contains));
    }

    Dictionary<string, SourceFile> sources = new(StringComparer.Ordinal);
    foreach (Compilation compilation in compilations)
    {
      foreach (SyntaxTree syntaxTree in compilation.SyntaxTrees)
      {
        string path = syntaxTree.FilePath;
        if (models.Contains(path) && (!files.TryGetValue(path, out FileRead? fileRead) || fileRead.Text is not null))
        {
          sources.TryAdd(path, new SourceFile(DiagramReferences.RelativePath(repositoryRoot, path), syntaxTree.GetText().ToString(), syntaxTree, compilation));
        }
      }
    }

    foreach (string model in models.Order(StringComparer.Ordinal))
    {
      SourceFile? sourceFile = sources.GetValueOrDefault(model);
      FileRead fileRead = sourceFile is not null ? new FileRead(sourceFile.Text, []) : files.GetValueOrDefault(model) ?? ReadFile(repositoryRoot, model);
      diagramCatalog = RereadModel(diagramCatalog, model, fileRead, sourceFile, version);
    }

    if (!compilations.SequenceEqual(diagramCatalog.Compilations))
    {
      diagramCatalog = diagramCatalog with { Compilations = compilations, Version = version };
    }

    return solution ? RereadSolution(diagramCatalog, version) : diagramCatalog;
  }

  private sealed record FileRead(string? Text, ImmutableArray<DiagramDiagnostic> Errors);

  private DiagramCatalog RereadModel(DiagramCatalog diagramCatalog, string filePath, FileRead fileRead, SourceFile? sourceFile, long version)
  {
    string relativePath = DiagramReferences.RelativePath(diagramCatalog.RepositoryRoot, filePath);
    DiagramEntry[] previousDiagramEntries = [.. diagramCatalog.Entries.Where(diagramEntry => !diagramEntry.IsSolutionDiagram && diagramEntry.RelativePath == relativePath)];
    ImmutableArray<DiagramDiagnostic> fileSyntaxErrors = fileRead.Errors;
    string? source = fileRead.Text;
    List<DiagramEntry> readDiagramEntries = [];
    if (source is not null && (previousDiagramEntries.Length > 0 || HasMarker(source)))
    {
      sourceFile ??= new SourceFile(filePath, relativePath, source);
      fileSyntaxErrors = sourceFile.SyntaxErrors(sourceFile.SyntaxTree.GetRoot());
      readDiagramEntries = ReadModels(diagramCatalog.RepositoryRoot, sourceFile, previousDiagramEntries);
    }

    List<DiagramEntry> fileDiagramEntries = [];
    foreach (DiagramEntry readDiagramEntry in readDiagramEntries)
    {
      DiagramEntry? previousDiagramEntry = previousDiagramEntries.FirstOrDefault(diagramEntry => diagramEntry.Id == readDiagramEntry.Id);
      if (previousDiagramEntry is null && previousDiagramEntries.Length == 1 && readDiagramEntries.Count == 1 && previousDiagramEntries[0].DiagramKind == readDiagramEntry.DiagramKind)
      {
        previousDiagramEntry = previousDiagramEntries[0];
      }

      DiagramEntry fileDiagramEntry = readDiagramEntry.KeepDrawingOf(previousDiagramEntry);
      fileDiagramEntries.Add(previousDiagramEntry is null ? fileDiagramEntry : fileDiagramEntry with { Id = previousDiagramEntry.Id });
    }

    if (!fileSyntaxErrors.IsEmpty)
    {
      foreach (DiagramEntry previousDiagramEntry in previousDiagramEntries)
      {
        if (!fileDiagramEntries.Any(diagramEntry => diagramEntry.Id == previousDiagramEntry.Id))
        {
          fileDiagramEntries.Add(previousDiagramEntry with { IsStale = previousDiagramEntry.Svg is not null, Diagnostics = fileSyntaxErrors, Source = source ?? previousDiagramEntry.Source });
        }
      }
    }

    ImmutableArray<DiagramEntry> diagramEntries =
    [
      .. diagramCatalog.Entries.Where(diagramEntry => diagramEntry.IsSolutionDiagram || diagramEntry.RelativePath != relativePath),
      .. fileDiagramEntries,
    ];
    return diagramCatalog with { Entries = diagramEntries, Version = version };
  }

  public DiagramCatalog RereadSolution(DiagramCatalog diagramCatalog, long version)
  {
    ArgumentNullException.ThrowIfNull(diagramCatalog);
    DiagramEntry[] previousDiagramEntries = [.. diagramCatalog.Entries.Where(diagramEntry => diagramEntry.IsSolutionDiagram)];
    ImmutableArray<DiagramEntry> diagramEntries =
    [
      .. ReadSolution(diagramCatalog.RepositoryRoot, diagramCatalog.Source, diagramCatalog.ProjectPaths, previousDiagramEntries)
        .Select(diagramEntry => diagramEntry.KeepDrawingOf(previousDiagramEntries.FirstOrDefault(previousDiagramEntry => previousDiagramEntry.Id == diagramEntry.Id))),
      .. diagramCatalog.Entries.Where(diagramEntry => !diagramEntry.IsSolutionDiagram),
    ];
    return diagramCatalog with { Entries = diagramEntries, Version = version };
  }

  internal static bool IsLiveModelFile(DiagramCatalog diagramCatalog, string filePath) =>
    IsModelFile(diagramCatalog.RepositoryRoot, filePath)
    && diagramCatalog.ProjectPaths.Any(projectPath => IsUnder(Path.GetDirectoryName(projectPath)!, filePath));

  internal static bool IsUnder(string folder, string filePath)
  {
    string relative = Path.GetRelativePath(folder, filePath);
    return !Path.IsPathRooted(relative) && relative != ".." && relative != "."
      && !relative.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal);
  }

  public static bool IsModelFile(string repositoryRoot, string filePath)
  {
    if (!filePath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
    {
      return false;
    }

    return IsModelFolder(repositoryRoot, Path.GetDirectoryName(Path.GetFullPath(filePath))!);
  }

  internal static bool IsModelFolder(string repositoryRoot, string folder)
  {
    string relativePath = Path.GetRelativePath(repositoryRoot, folder);
    if (relativePath == ".")
    {
      return true;
    }

    if (relativePath.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relativePath))
    {
      return false;
    }

    string[] segments = relativePath.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries);
    return !segments.Any(segment => segment.StartsWith('.') || segment.Equals("bin", StringComparison.OrdinalIgnoreCase) || segment.Equals("obj", StringComparison.OrdinalIgnoreCase));
  }

  private List<DiagramEntry> ReadSolution(string repositoryRoot, string solutionPath, IEnumerable<string> projectPaths, DiagramEntry[] previousDiagramEntries)
  {
    if (SolutionDiagramReaders.Length == 0)
    {
      return [];
    }

    SolutionFile solutionFile = new(repositoryRoot, solutionPath, projectPaths);
    string? source;
    try
    {
      source = File.ReadAllText(solutionPath);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
      source = null;
    }

    List<DiagramEntry> diagramEntries = [];
    foreach (ISolutionDiagramReader solutionDiagramReader in SolutionDiagramReaders)
    {
      diagramEntries.AddRange(ReadEntries(solutionDiagramReader, () => solutionDiagramReader.Read(solutionFile),
        repositoryRoot, solutionPath, solutionFile.RelativePath, source, previousDiagramEntries, solution: true));
    }

    return diagramEntries;
  }

  private static List<DiagramEntry> ReadEntries
  (
    object reader,
    Func<IEnumerable<ModelReading>> read,
    string repositoryRoot,
    string filePath,
    string relativePath,
    string? source,
    DiagramEntry[] previousDiagramEntries,
    bool solution
  )
  {
    string readerName = reader.GetType().FullName ?? reader.GetType().Name;
    try
    {
      return [.. read().Select(modelReading => ToDiagramEntry(modelReading, filePath, relativePath, source) with
      {
        ReaderName = readerName,
        IsSolutionDiagram = solution,
        DependencyPaths = [.. modelReading.DependencyPaths.Select(path => Path.GetFullPath(path, repositoryRoot))],
      })];
    }
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
      DiagramDiagnostic diagramDiagnostic = DiagramDiagnostic.Error($"{readerName}: {exception.Message}", relativePath, 0);
      List<DiagramEntry> failed = [.. previousDiagramEntries.Where(diagramEntry => diagramEntry.ReaderName == readerName)
        .Select(diagramEntry => diagramEntry with { Source = source, Diagnostics = [diagramDiagnostic], IsStale = diagramEntry.Svg is not null })];
      if (failed.Count > 0)
      {
        return failed;
      }

      return [new DiagramEntry
      {
        Id = DiagramEntry.IdFor(ReaderErrorDiagramKind, relativePath, readerName),
        DiagramKind = ReaderErrorDiagramKind,
        Name = readerName,
        ReaderName = readerName,
        FilePath = filePath,
        RelativePath = relativePath,
        Source = source,
        IsSolutionDiagram = solution,
        Diagnostics = [diagramDiagnostic],
      }];
    }
  }

  private static DiagramEntry ToDiagramEntry(ModelReading modelReading, string filePath, string relativePath, string? source) =>
    new()
    {
      Id = DiagramEntry.IdFor(modelReading.DiagramKind, relativePath, modelReading.Name),
      DiagramKind = modelReading.DiagramKind,
      Name = modelReading.Name,
      FilePath = filePath,
      RelativePath = relativePath,
      Line = modelReading.Line,
      Svg = modelReading.Svg,
      Mermaid = modelReading.Mermaid,
      Source = source,
      Diagnostics = modelReading.Diagnostics,
      Elements = modelReading.Elements,
    };

  private static Compilation UpdateCompilation
  (
    Compilation compilation,
    Dictionary<string, FileRead> files,
    Dictionary<Compilation, Compilation> updates
  )
  {
    if (updates.TryGetValue(compilation, out Compilation? updatedCompilation))
    {
      return updatedCompilation;
    }

    updatedCompilation = compilation;
    foreach (CompilationReference compilationReference in compilation.References.OfType<CompilationReference>())
    {
      Compilation referencedCompilation = UpdateCompilation(compilationReference.Compilation, files, updates);
      if (referencedCompilation != compilationReference.Compilation)
      {
        updatedCompilation = updatedCompilation.ReplaceReference(compilationReference, referencedCompilation.ToMetadataReference(compilationReference.Properties.Aliases, compilationReference.Properties.EmbedInteropTypes));
      }
    }

    foreach (SyntaxTree syntaxTree in compilation.SyntaxTrees)
    {
      if (files.TryGetValue(syntaxTree.FilePath, out FileRead? fileRead) && fileRead.Errors.IsEmpty)
      {
        updatedCompilation = ReplaceText(updatedCompilation, syntaxTree, fileRead.Text ?? string.Empty, out _);
      }
    }

    updates.Add(compilation, updatedCompilation);
    return updatedCompilation;
  }

  private static Compilation ReplaceText(Compilation compilation, SyntaxTree syntaxTree, string text, out SyntaxTree currentSyntaxTree)
  {
    currentSyntaxTree = syntaxTree;
    if (syntaxTree.GetText().ToString() == text)
    {
      return compilation;
    }

    currentSyntaxTree = syntaxTree.WithChangedText(Microsoft.CodeAnalysis.Text.SourceText.From(text, syntaxTree.Encoding));
    return compilation.ReplaceSyntaxTree(syntaxTree, currentSyntaxTree);
  }

  private static FileRead ReadFile(string repositoryRoot, string filePath)
  {
    try
    {
      return new FileRead(File.Exists(filePath) ? File.ReadAllText(filePath) : null, []);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
      return new FileRead(null, [DiagramDiagnostic.Error($"The file could not be read: {exception.Message}", DiagramReferences.RelativePath(repositoryRoot, filePath), 0)]);
    }
  }

  private bool HasMarker(string text) =>
    DiagramModelReaders.Any(diagramModelReader => text.Contains(diagramModelReader.Marker, StringComparison.Ordinal));

  private List<DiagramEntry> ReadModels(string repositoryRoot, SourceFile sourceFile, DiagramEntry[] previousDiagramEntries)
  {
    List<DiagramEntry> diagramEntries = [];
    foreach (IDiagramModelReader diagramModelReader in DiagramModelReaders)
    {
      if (sourceFile.Text.Contains(diagramModelReader.Marker, StringComparison.Ordinal))
      {
        diagramEntries.AddRange(ReadEntries(diagramModelReader, () => diagramModelReader.Read(sourceFile),
          repositoryRoot, sourceFile.FilePath, sourceFile.RelativePath, sourceFile.Text, previousDiagramEntries, solution: false));
      }
    }

    return diagramEntries;
  }
}
