#region Purpose
// Builds a repository's diagram catalog, and rebuilds the part of it a changed file touches.
#endregion

#region Design
// Materialize here because an iterator can fail after yielding a reading.
// Expand once against the original snapshot. Two changed inputs can share a model.
// BuildAsync loads the root .slnx through the Repo Explorer's IRepositoryLoader (MSBuildWorkspace,
// design-time only), takes the solution's C# documents and project files, and releases its
// lease: the catalog keeps paths and drawings, never the Roslyn solution. Each document is read
// from disk and parsed only when its text holds a reader's Marker. Each ISolutionDiagramReader is
// read once from the same .slnx (ReadSolution). The builder knows no diagram kind: every reader is a
// provider's registration, and with none registered the catalog is empty.
// Reread is the live reload: it re-reads one .cs file and swaps that file's entries. An entry whose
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
    string[] documentPaths =
    [
      .. solution.Projects
        .SelectMany(project => project.Documents)
        .Select(document => document.FilePath)
        .OfType<string>()
        .Where(filePath => IsModelFile(repositoryRoot, filePath))
        .Distinct(StringComparer.Ordinal)
        .Order(StringComparer.Ordinal)
    ];

    List<DiagramEntry> diagramEntries = [.. ReadSolution(repositoryRoot, solutionPath, projectPaths, [])];
    foreach (string documentPath in documentPaths)
    {
      cancellationToken.ThrowIfCancellationRequested();
      diagramEntries.AddRange(ReadFile(repositoryRoot, documentPath));
    }

    stopwatch.Stop();
    DiagramCatalog diagramCatalog = new(repositoryRoot, solutionPath, [.. diagramEntries], repositoryLoad.Diagnostics, stopwatch.Elapsed, version)
    {
      ProjectPaths = [.. projectPaths],
    };
    return new DiagramCatalogResult(repositoryRoot, null, diagramCatalog);
  }

  public DiagramCatalog Reread(DiagramCatalog diagramCatalog, string filePath, long version)
  {
    ArgumentNullException.ThrowIfNull(diagramCatalog);
    ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
    return RereadChanges(diagramCatalog, [Path.GetFullPath(filePath)], false, version);
  }

  internal DiagramCatalog RereadChanges(DiagramCatalog diagramCatalog, HashSet<string> paths, bool solution, long version)
  {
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

    foreach (string model in models.Order(StringComparer.Ordinal))
    {
      diagramCatalog = RereadModel(diagramCatalog, model, version);
    }

    return solution ? RereadSolution(diagramCatalog, version) : diagramCatalog;
  }

  private DiagramCatalog RereadModel(DiagramCatalog diagramCatalog, string filePath, long version)
  {
    string relativePath = DiagramReferences.RelativePath(diagramCatalog.RepositoryRoot, filePath);
    DiagramEntry[] previousDiagramEntries = [.. diagramCatalog.Entries.Where(diagramEntry => !diagramEntry.IsSolutionDiagram && diagramEntry.RelativePath == relativePath)];
    bool exists = File.Exists(filePath);
    ImmutableArray<DiagramDiagnostic> fileSyntaxErrors = [];
    string? source = null;
    List<DiagramEntry> readDiagramEntries = exists ? ReadFile(diagramCatalog.RepositoryRoot, filePath, previousDiagramEntries, out fileSyntaxErrors, out source) : [];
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

    if (exists && !fileSyntaxErrors.IsEmpty)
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

  private List<DiagramEntry> ReadFile(string repositoryRoot, string filePath) =>
    ReadFile(repositoryRoot, filePath, [], out _, out _);

  private List<DiagramEntry> ReadFile
  (
    string repositoryRoot,
    string filePath,
    DiagramEntry[] previousDiagramEntries,
    out ImmutableArray<DiagramDiagnostic> fileSyntaxErrors,
    out string? source
  )
  {
    fileSyntaxErrors = [];
    source = null;
    string relativePath = DiagramReferences.RelativePath(repositoryRoot, filePath);
    string text;
    try
    {
      text = File.ReadAllText(filePath);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
      fileSyntaxErrors = [DiagramDiagnostic.Error($"The file could not be read: {exception.Message}", relativePath, 0)];
      return [];
    }

    source = text;
    IDiagramModelReader[] diagramModelReaders = [.. DiagramModelReaders.Where(diagramModelReader => text.Contains(diagramModelReader.Marker, StringComparison.Ordinal))];
    if (diagramModelReaders.Length == 0 && previousDiagramEntries.Length == 0)
    {
      return [];
    }

    SourceFile sourceFile = new(filePath, relativePath, text);
    fileSyntaxErrors = sourceFile.SyntaxErrors(sourceFile.SyntaxTree.GetRoot());
    List<DiagramEntry> diagramEntries = [];
    foreach (IDiagramModelReader diagramModelReader in diagramModelReaders)
    {
      diagramEntries.AddRange(ReadEntries(diagramModelReader, () => diagramModelReader.Read(sourceFile),
        repositoryRoot, filePath, relativePath, text, previousDiagramEntries, solution: false));
    }

    return diagramEntries;
  }
}
