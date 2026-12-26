#region Purpose
// Builds a repository's diagram catalog, and rebuilds the part of it a changed file touches.
#endregion

#region Design
// BuildAsync loads the root .slnx through the Repo Explorer's IRepositoryLoader (MSBuildWorkspace,
// design-time only), takes the solution's C# documents and project files, and disposes the
// workspace. Only projects with a matching marker need a compilation. The catalog retains their
// immutable snapshots so RereadBatch can update edited trees without reopening the workspace.
// Linked files are read once in the first owning project. Each ISolutionDiagramReader is
// read once from the same .slnx (ReadSolution). The builder knows no diagram kind: every reader is a
// provider's registration, and with none registered the catalog is empty.
// RereadBatch applies all changes before reading models. It updates referenced compilations first,
// sharing the result across dependents. Empty trees preserve ownership across delete and restore.
// Changed files and existing models in affected projects are read once per batch. An entry whose
// new reading has no drawing keeps its previous one (DiagramEntry.KeepDrawingOf). A model whose
// chain no longer parses, so no reader finds it, stays in the catalog, stale, under the file's
// syntax errors. Reread parses the file even when no reader's Marker is left in it (an edit of the
// Named line itself), and a read that throws (an editor still holding the file) is an error that
// keeps the file's models stale too. A model is removed only when its file is deleted, or the file
// is read, parses, and no longer holds it. A re-read model keeps the id of
// the entry it replaces (the same id, or the file's only model of that kind, renamed), so the page
// keeps it selected. RereadSolution redraws the
// solution diagrams after a project or solution file changes.
// A file under bin, obj, or a folder starting with a dot is not a model file.
#endregion

namespace TimeWarp.DevTools.Diagrams.Catalog;

public sealed class DiagramCatalogBuilder
{
  private readonly IRepositoryLoader RepositoryLoader;
  private readonly IDiagramModelReader[] DiagramModelReaders;
  private readonly ISolutionDiagramReader[] SolutionDiagramReaders;

  public DiagramCatalogBuilder
  (
    IRepositoryLoader repositoryLoader,
    IEnumerable<IDiagramModelReader> diagramModelReaders,
    IEnumerable<ISolutionDiagramReader> solutionDiagramReaders
  )
  {
    RepositoryLoader = repositoryLoader ?? throw new ArgumentNullException(nameof(repositoryLoader));
    ArgumentNullException.ThrowIfNull(diagramModelReaders);
    ArgumentNullException.ThrowIfNull(solutionDiagramReaders);
    DiagramModelReaders = [.. diagramModelReaders];
    SolutionDiagramReaders = [.. solutionDiagramReaders];
  }

  public async Task<DiagramCatalogResult> BuildAsync(string repositoryRoot, long version, CancellationToken cancellationToken)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(repositoryRoot);
    Stopwatch stopwatch = Stopwatch.StartNew();
    using RepositoryLoad repositoryLoad = await RepositoryLoader.LoadAsync(repositoryRoot, cancellationToken).ConfigureAwait(false);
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
    List<DiagramEntry> diagramEntries = [.. ReadSolution(repositoryRoot, solutionPath, projectPaths)];
    foreach (Document document in documents)
    {
      cancellationToken.ThrowIfCancellationRequested();
      string filePath = document.FilePath!;
      string relativePath = DiagramReferences.RelativePath(repositoryRoot, filePath);
      if (ReadText(filePath, relativePath, out _) is not string text || !HasMarker(text))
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

      diagramEntries.AddRange(ReadModels(sourceFile));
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
    Dictionary<string, FileRead> files = new(StringComparer.Ordinal);
    foreach (string filePath in filePaths)
    {
      ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
      string relativePath = DiagramReferences.RelativePath(diagramCatalog.RepositoryRoot, filePath);
      ImmutableArray<DiagramDiagnostic> errors = [];
      string? text = File.Exists(filePath) ? ReadText(filePath, relativePath, out errors) : null;
      files[filePath] = new FileRead(text, errors);
    }

    Dictionary<Compilation, Compilation> updates = [];
    ImmutableArray<Compilation> compilations = [.. diagramCatalog.Compilations.Select(compilation => UpdateCompilation(compilation, files, updates))];
    HashSet<string> models = new(diagramCatalog.Entries.Where(diagramEntry => !diagramEntry.IsSolutionDiagram).Select(diagramEntry => diagramEntry.FilePath).OfType<string>(), StringComparer.Ordinal);
    Dictionary<string, SourceFile> sources = new(StringComparer.Ordinal);
    foreach (Compilation compilation in compilations)
    {
      bool changed = !diagramCatalog.Compilations.Contains(compilation);
      foreach (SyntaxTree syntaxTree in compilation.SyntaxTrees)
      {
        string path = syntaxTree.FilePath;
        if (changed && models.Contains(path) && !files.ContainsKey(path))
        {
          files.Add(path, new FileRead(syntaxTree.GetText().ToString(), []));
        }

        if (files.TryGetValue(path, out FileRead? fileRead) && fileRead.Text is string text && (models.Contains(path) || HasMarker(text)))
        {
          sources.TryAdd(path, new SourceFile(DiagramReferences.RelativePath(diagramCatalog.RepositoryRoot, path), text, syntaxTree, compilation));
        }
      }
    }

    foreach ((string path, FileRead fileRead) in files)
    {
      if (models.Contains(path) || (fileRead.Text is string text && HasMarker(text)))
      {
        diagramCatalog = RereadFile(diagramCatalog, path, fileRead, sources.GetValueOrDefault(path));
      }
    }

    return diagramCatalog with { Compilations = compilations, Version = version };
  }

  private sealed record FileRead(string? Text, ImmutableArray<DiagramDiagnostic> Errors);

  private DiagramCatalog RereadFile(DiagramCatalog diagramCatalog, string filePath, FileRead fileRead, SourceFile? sourceFile)
  {
    string relativePath = DiagramReferences.RelativePath(diagramCatalog.RepositoryRoot, filePath);
    DiagramEntry[] previousDiagramEntries = [.. diagramCatalog.Entries.Where(diagramEntry => !diagramEntry.IsSolutionDiagram && diagramEntry.RelativePath == relativePath)];
    ImmutableArray<DiagramDiagnostic> fileSyntaxErrors = fileRead.Errors;
    string? source = fileRead.Text;
    List<DiagramEntry> readDiagramEntries = [];
    if (source is not null)
    {
      sourceFile ??= new SourceFile(filePath, relativePath, source);
      fileSyntaxErrors = sourceFile.SyntaxErrors(sourceFile.SyntaxTree.GetRoot());
      readDiagramEntries = ReadModels(sourceFile);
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
    return diagramCatalog with { Entries = diagramEntries };
  }

  public DiagramCatalog RereadSolution(DiagramCatalog diagramCatalog, long version)
  {
    ArgumentNullException.ThrowIfNull(diagramCatalog);
    DiagramEntry[] previousDiagramEntries = [.. diagramCatalog.Entries.Where(diagramEntry => diagramEntry.IsSolutionDiagram)];
    ImmutableArray<DiagramEntry> diagramEntries =
    [
      .. ReadSolution(diagramCatalog.RepositoryRoot, diagramCatalog.Source, diagramCatalog.ProjectPaths)
        .Select(diagramEntry => diagramEntry.KeepDrawingOf(previousDiagramEntries.FirstOrDefault(previousDiagramEntry => previousDiagramEntry.Id == diagramEntry.Id))),
      .. diagramCatalog.Entries.Where(diagramEntry => !diagramEntry.IsSolutionDiagram),
    ];
    return diagramCatalog with { Entries = diagramEntries, Version = version };
  }

  public static bool IsModelFile(string repositoryRoot, string filePath)
  {
    if (!filePath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
    {
      return false;
    }

    string relativePath = Path.GetRelativePath(repositoryRoot, filePath);
    if (relativePath.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relativePath))
    {
      return false;
    }

    string[] segments = relativePath.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries);
    return !segments[..^1].Any(segment => segment.StartsWith('.') || segment.Equals("bin", StringComparison.OrdinalIgnoreCase) || segment.Equals("obj", StringComparison.OrdinalIgnoreCase));
  }

  private List<DiagramEntry> ReadSolution(string repositoryRoot, string solutionPath, IEnumerable<string> projectPaths)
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
      foreach (ModelReading modelReading in solutionDiagramReader.Read(solutionFile))
      {
        diagramEntries.Add(ToDiagramEntry(modelReading, solutionPath, solutionFile.RelativePath, source) with { IsSolutionDiagram = true });
      }
    }

    return diagramEntries;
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

  private static string? ReadText(string filePath, string relativePath, out ImmutableArray<DiagramDiagnostic> fileSyntaxErrors)
  {
    fileSyntaxErrors = [];
    try
    {
      return File.ReadAllText(filePath);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
      fileSyntaxErrors = [DiagramDiagnostic.Error($"The file could not be read: {exception.Message}", relativePath, 0)];
      return null;
    }
  }

  private bool HasMarker(string text) =>
    DiagramModelReaders.Any(diagramModelReader => text.Contains(diagramModelReader.Marker, StringComparison.Ordinal));

  private List<DiagramEntry> ReadModels(SourceFile sourceFile)
  {
    List<DiagramEntry> diagramEntries = [];
    foreach (IDiagramModelReader diagramModelReader in DiagramModelReaders)
    {
      if (!sourceFile.Text.Contains(diagramModelReader.Marker, StringComparison.Ordinal))
      {
        continue;
      }

      foreach (ModelReading modelReading in diagramModelReader.Read(sourceFile))
      {
        diagramEntries.Add(ToDiagramEntry(modelReading, sourceFile.FilePath, sourceFile.RelativePath, sourceFile.Text));
      }
    }

    return diagramEntries;
  }
}
