#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:project $(SourceDirectory)timewarp-dev-tools-diagrams/timewarp-dev-tools-diagrams.csproj
#:project $(TestsDirectory)timewarp-dev-tools-diagrams-test-providers/timewarp-dev-tools-diagrams-test-providers.csproj
#:property PublishAot=false

#region Purpose
// DiagramCatalogBuilder.Reread and DiagramWorkspace keep the last good drawing, stale, while a live
// edit leaves a model unreadable, and redraw it once the edit reads again. The models come from the fake
// providers; the catalog draws nothing itself.
#endregion

#region Design
// Fixture: tests/fixtures/diagrams/sample-repository, edited only in a temporary copy. The catalog
// comes from FolderRepositoryLoader, an AdhocWorkspace over a folder's .cs and .csproj files, so no
// restore or design-time build is needed. The loader and TemporaryCopy repeat the ones in
// diagram-catalog.build.cs because each runfile compiles alone. The readers are the fake providers in
// tests/timewarp-dev-tools-diagrams-test-providers (a state machine and a class model reader and an
// observed package solution reader): the platform ships no reader, and a domain package would close a
// dependency ring. The fixture's door-model project references door-contracts. MethodGroupReader
// records each binding and returns a model even on failure so helper edits can repair it.
// The unreadable-file test holds the file with FileShare.None and, off Windows, clears its mode, so
// the re-read throws; when the read still succeeds (root), there is no failed read to check.
// The live-reload test runs DiagramWorkspace with a short debounce and waits for CatalogChanged.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace DiagramCatalog_
{
  using System.Collections.Immutable;
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp.Syntax;
  using Microsoft.CodeAnalysis.Text;
  using TimeWarp.DevTools.Diagrams.Reading;
  using Microsoft.Extensions.Logging.Abstractions;
  using Microsoft.Extensions.Options;
  using TimeWarp.DevTools.Diagrams;
  using TimeWarp.DevTools.Diagrams.Catalog;
  using TimeWarp.DevTools.Diagrams.TestProviders;
  using TimeWarp.DevTools.RepoExplorer.Loading;

  [TestTag("Diagrams")]
  [Timeout(120_000)]
  public class Reread_Given_
  {
    private const string MachinePath = "source/door-model/door-machine.cs";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Reread_Given_>();

    public static async Task ProjectCompilation_Should_BindSiblingMethodGroupsOnLoadAndEdit()
    {
      using TemporaryCopy temporaryCopy = TemporaryCopy.Of(Fixture("sample-repository"));
      string machineFile = Path.Combine(temporaryCopy.Root, MachinePath);
      string helperFile = Path.Combine(Path.GetDirectoryName(machineFile)!, "guards.cs");
      await File.WriteAllTextAsync(helperFile, "static class Guards { public static bool Open() => true; }");
      await File.WriteAllTextAsync(machineFile, "class Door { System.Func<bool> Guard = Guards.Open; }");
      MethodGroupReader methodGroupReader = new();
      DiagramCatalogBuilder diagramCatalogBuilder = new(new FolderRepositoryLoader(), [methodGroupReader], []);
      DiagramCatalog diagramCatalog = (await diagramCatalogBuilder.BuildAsync(temporaryCopy.Root, 1, CancellationToken.None)).DiagramCatalog!;
      methodGroupReader.MethodNames.ShouldBe(["Open"]);

      await File.WriteAllTextAsync(helperFile, "static class Guards { public static bool Close() => false; }");
      await File.WriteAllTextAsync(machineFile, "class Door { System.Func<bool> Guard = Guards.Close; }");
      diagramCatalogBuilder.RereadBatch(diagramCatalog, [machineFile, helperFile], 2);
      methodGroupReader.MethodNames.ShouldBe(["Open", "Close"]);
    }

    public static async Task HelperEdit_Should_RepairAnUnresolvedModel()
    {
      using TemporaryCopy temporaryCopy = TemporaryCopy.Of(Fixture("sample-repository"));
      string helperFile = Path.Combine(temporaryCopy.Root, "source/door-model/guards.cs");
      await File.WriteAllTextAsync(helperFile, "static class Guards { }");
      await File.WriteAllTextAsync(Path.Combine(temporaryCopy.Root, MachinePath), "class Door { System.Func<bool> Guard = Guards.Close; }");
      MethodGroupReader methodGroupReader = new();
      DiagramCatalogBuilder diagramCatalogBuilder = new(new FolderRepositoryLoader(), [methodGroupReader], []);
      DiagramCatalog diagramCatalog = (await diagramCatalogBuilder.BuildAsync(temporaryCopy.Root, 1, CancellationToken.None)).DiagramCatalog!;
      Machine(diagramCatalog).HasErrors.ShouldBeTrue();

      await File.WriteAllTextAsync(helperFile, "static class Guards { public static bool Close() => true; }");
      Machine(diagramCatalogBuilder.Reread(diagramCatalog, helperFile, 2)).Svg.ShouldBe("Close");
      methodGroupReader.MethodNames.ShouldBe(["unresolved", "Close"]);
    }

    public static async Task ReferencedHelper_Should_UpdateAcrossDeletionAndRestore()
    {
      using TemporaryCopy temporaryCopy = TemporaryCopy.Of(Fixture("sample-repository"));
      string helperFile = Path.Combine(temporaryCopy.Root, "source/door-contracts/guards.cs");
      string machineFile = Path.Combine(temporaryCopy.Root, MachinePath);
      await File.WriteAllTextAsync(helperFile, "public static class Guards { public static bool Open() => true; }");
      await File.WriteAllTextAsync(machineFile, "class Door { System.Func<bool> Guard = Guards.Open; }");
      MethodGroupReader methodGroupReader = new();
      DiagramCatalogBuilder diagramCatalogBuilder = new(new FolderRepositoryLoader(), [methodGroupReader], []);
      DiagramCatalog diagramCatalog = (await diagramCatalogBuilder.BuildAsync(temporaryCopy.Root, 1, CancellationToken.None)).DiagramCatalog!;
      Machine(diagramCatalog).Svg.ShouldBe("Open");

      File.Delete(helperFile);
      diagramCatalog = diagramCatalogBuilder.Reread(diagramCatalog, helperFile, 2);
      Machine(diagramCatalog).IsStale.ShouldBeTrue();
      Machine(diagramCatalog).Svg.ShouldBe("Open");

      await File.WriteAllTextAsync(helperFile, "public static class Guards { public static bool Open() => false; }");
      diagramCatalog = diagramCatalogBuilder.Reread(diagramCatalog, helperFile, 3);
      Machine(diagramCatalog).IsStale.ShouldBeFalse();

      await File.WriteAllTextAsync(helperFile, "public static class Guards { public static bool Close() => true; }");
      diagramCatalog = diagramCatalogBuilder.Reread(diagramCatalog, helperFile, 4);
      await File.WriteAllTextAsync(machineFile, "class Door { System.Func<bool> Guard = Guards.Close; }");
      Machine(diagramCatalogBuilder.Reread(diagramCatalog, machineFile, 5)).Svg.ShouldBe("Close");
      methodGroupReader.MethodNames.ShouldBe(["Open", "unresolved", "Open", "unresolved", "Close"]);
    }

    public static async Task BrokenEdit_Should_KeepTheLastGoodDrawingStale()
    {
      using TemporaryCopy temporaryCopy = TemporaryCopy.Of(Fixture("sample-repository"));
      DiagramCatalogBuilder diagramCatalogBuilder = CatalogBuilder(temporaryCopy.Root);
      DiagramCatalog diagramCatalog = (await diagramCatalogBuilder.BuildAsync(temporaryCopy.Root, 1, CancellationToken.None)).DiagramCatalog!;
      DiagramEntry goodDiagramEntry = Machine(diagramCatalog);
      string machineFile = Path.Combine(temporaryCopy.Root, MachinePath);
      string text = await File.ReadAllTextAsync(machineFile);

      await File.WriteAllTextAsync(machineFile, text.Replace(".State(DoorState.Locked)", ".State(DoorState.Locked", StringComparison.Ordinal));
      DiagramCatalog brokenDiagramCatalog = diagramCatalogBuilder.Reread(diagramCatalog, machineFile, 2);
      DiagramEntry brokenDiagramEntry = Machine(brokenDiagramCatalog);

      brokenDiagramEntry.Id.ShouldBe(goodDiagramEntry.Id);
      brokenDiagramEntry.IsStale.ShouldBeTrue();
      brokenDiagramEntry.Svg.ShouldBe(goodDiagramEntry.Svg);
      brokenDiagramEntry.HasErrors.ShouldBeTrue();
      brokenDiagramEntry.Source.ShouldNotBe(goodDiagramEntry.Source);
      brokenDiagramCatalog.Version.ShouldBe(2);
      brokenDiagramCatalog.Entries.Length.ShouldBe(diagramCatalog.Entries.Length);

      await File.WriteAllTextAsync(machineFile, text.Replace("GoTo(DoorState.Locked)", "GoTo(DoorState.Jammed)", StringComparison.Ordinal));
      DiagramEntry invalidDiagramEntry = Machine(diagramCatalogBuilder.Reread(brokenDiagramCatalog, machineFile, 3));
      invalidDiagramEntry.IsStale.ShouldBeTrue();
      invalidDiagramEntry.Svg.ShouldBe(goodDiagramEntry.Svg);
      invalidDiagramEntry.Diagnostics.ShouldContain(diagramDiagnostic => diagramDiagnostic.IsError && diagramDiagnostic.Message.Contains("Jammed", StringComparison.Ordinal));

      await File.WriteAllTextAsync(machineFile, text.Replace(".State(DoorState.Locked)", ".State(DoorState.Locked)\n        .On<OpenDoor>().GoTo(DoorState.Opened).Done()", StringComparison.Ordinal));
      DiagramEntry fixedDiagramEntry = Machine(diagramCatalogBuilder.Reread(brokenDiagramCatalog, machineFile, 4));
      fixedDiagramEntry.Id.ShouldBe(goodDiagramEntry.Id);
      fixedDiagramEntry.IsStale.ShouldBeFalse();
      fixedDiagramEntry.HasErrors.ShouldBeFalse();
      fixedDiagramEntry.Svg.ShouldNotBe(goodDiagramEntry.Svg);
      fixedDiagramEntry.Mermaid.ShouldNotBeNull();
      fixedDiagramEntry.Mermaid.ShouldContain("Locked --> Opened : OpenDoor");
    }

    public static async Task BrokenNamedLine_Should_KeepTheLastGoodDrawingStale()
    {
      using TemporaryCopy temporaryCopy = TemporaryCopy.Of(Fixture("sample-repository"));
      DiagramCatalogBuilder diagramCatalogBuilder = CatalogBuilder(temporaryCopy.Root);
      DiagramCatalog diagramCatalog = (await diagramCatalogBuilder.BuildAsync(temporaryCopy.Root, 1, CancellationToken.None)).DiagramCatalog!;
      DiagramEntry goodDiagramEntry = Machine(diagramCatalog);
      string machineFile = Path.Combine(temporaryCopy.Root, MachinePath);
      string text = await File.ReadAllTextAsync(machineFile);

      await File.WriteAllTextAsync(machineFile, text.Replace("Machine.Named<DoorState, DoorLog>(\"door\")", "Machine.Name<DoorState, DoorLog>(\"door\"", StringComparison.Ordinal));
      DiagramCatalog brokenDiagramCatalog = diagramCatalogBuilder.Reread(diagramCatalog, machineFile, 2);
      DiagramEntry brokenDiagramEntry = Machine(brokenDiagramCatalog);

      brokenDiagramEntry.Id.ShouldBe(goodDiagramEntry.Id);
      brokenDiagramEntry.IsStale.ShouldBeTrue();
      brokenDiagramEntry.Svg.ShouldBe(goodDiagramEntry.Svg);
      brokenDiagramEntry.HasErrors.ShouldBeTrue();
      brokenDiagramEntry.Source.ShouldNotBeNull();
      brokenDiagramEntry.Source.ShouldContain("Machine.Name<DoorState, DoorLog>");
      brokenDiagramCatalog.Entries.Length.ShouldBe(diagramCatalog.Entries.Length);

      await File.WriteAllTextAsync(machineFile, "namespace DoorModel;\n\npublic static class DoorMachine { }\n");
      DiagramCatalog removedDiagramCatalog = diagramCatalogBuilder.Reread(brokenDiagramCatalog, machineFile, 3);
      removedDiagramCatalog.Entries.ShouldNotContain(diagramEntry => diagramEntry.DiagramKind == FakeStateMachineReader.StateMachineDiagramKind);
      removedDiagramCatalog.Entries.Length.ShouldBe(diagramCatalog.Entries.Length - 1);
    }

    public static async Task UnreadableFile_Should_KeepTheLastGoodDrawingStale()
    {
      using TemporaryCopy temporaryCopy = TemporaryCopy.Of(Fixture("sample-repository"));
      DiagramCatalogBuilder diagramCatalogBuilder = CatalogBuilder(temporaryCopy.Root);
      DiagramCatalog diagramCatalog = (await diagramCatalogBuilder.BuildAsync(temporaryCopy.Root, 1, CancellationToken.None)).DiagramCatalog!;
      DiagramEntry goodDiagramEntry = Machine(diagramCatalog);
      string machineFile = Path.Combine(temporaryCopy.Root, MachinePath);

      using FileStream heldFileStream = new(machineFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
      if (!OperatingSystem.IsWindows())
      {
        File.SetUnixFileMode(machineFile, UnixFileMode.None);
      }

      bool readable = CanRead(machineFile);
      DiagramEntry heldDiagramEntry = Machine(diagramCatalogBuilder.Reread(diagramCatalog, machineFile, 2));
      if (!OperatingSystem.IsWindows())
      {
        File.SetUnixFileMode(machineFile, UnixFileMode.UserRead | UnixFileMode.UserWrite);
      }

      if (readable)
      {
        heldDiagramEntry.IsStale.ShouldBeFalse();
        return;
      }

      heldDiagramEntry.Id.ShouldBe(goodDiagramEntry.Id);
      heldDiagramEntry.IsStale.ShouldBeTrue();
      heldDiagramEntry.Svg.ShouldBe(goodDiagramEntry.Svg);
      heldDiagramEntry.Source.ShouldBe(goodDiagramEntry.Source);
      heldDiagramEntry.Diagnostics.ShouldContain(diagramDiagnostic => diagramDiagnostic.IsError && diagramDiagnostic.Message.StartsWith("The file could not be read", StringComparison.Ordinal));
    }

    private static bool CanRead(string filePath)
    {
      try
      {
        _ = File.ReadAllText(filePath);
        return true;
      }
      catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
      {
        return false;
      }
    }

    public static async Task FileEdit_Should_LiveReloadThroughTheWatcher()
    {
      using TemporaryCopy temporaryCopy = TemporaryCopy.Of(Fixture("sample-repository"));
      using DiagramWorkspace diagramWorkspace = new
      (
        Options.Create(new DiagramsOptions { RepositoryRoot = temporaryCopy.Root, DebounceMilliseconds = 50 }),
        CatalogBuilder(temporaryCopy.Root),
        NullLogger<DiagramWorkspace>.Instance
      );
      DiagramCatalogResult loadedDiagramCatalogResult = await diagramWorkspace.LatestAsync(diagramWorkspace.GetAsync());
      diagramWorkspace.IsWatching.ShouldBeTrue();
      DiagramEntry beforeDiagramEntry = Machine(loadedDiagramCatalogResult.DiagramCatalog!);
      TaskCompletionSource<DiagramCatalogResult> changedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      diagramWorkspace.CatalogChanged += diagramCatalogResult =>
      {
        if (Machine(diagramCatalogResult.DiagramCatalog!).Svg != beforeDiagramEntry.Svg)
        {
          changedTaskCompletionSource.TrySetResult(diagramCatalogResult);
        }
      };

      string machineFile = Path.Combine(temporaryCopy.Root, MachinePath);
      string text = await File.ReadAllTextAsync(machineFile);
      await File.WriteAllTextAsync(machineFile, text.Replace("\"door\"", "\"door\"", StringComparison.Ordinal).Replace(".State(DoorState.Locked)", ".State(DoorState.Locked)\n        .On<OpenDoor>().GoTo(DoorState.Opened).Done()", StringComparison.Ordinal));

      DiagramCatalogResult changedDiagramCatalogResult = await changedTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(20));
      DiagramEntry afterDiagramEntry = Machine(changedDiagramCatalogResult.DiagramCatalog!);
      afterDiagramEntry.Id.ShouldBe(beforeDiagramEntry.Id);
      afterDiagramEntry.Mermaid!.ShouldContain("Locked --> Opened : OpenDoor");
      changedDiagramCatalogResult.DiagramCatalog!.Version.ShouldBeGreaterThan(loadedDiagramCatalogResult.DiagramCatalog!.Version);
      diagramWorkspace.LatestDiagramCatalogResult.ShouldBeSameAs(changedDiagramCatalogResult);
      (await diagramWorkspace.LatestAsync(diagramWorkspace.GetAsync())).ShouldBeSameAs(changedDiagramCatalogResult);

      diagramWorkspace.Dispose();
      diagramWorkspace.IsWatching.ShouldBeFalse();
    }

    private static DiagramEntry Machine(DiagramCatalog diagramCatalog) =>
      diagramCatalog.Entries.Single(diagramEntry => diagramEntry.DiagramKind == FakeStateMachineReader.StateMachineDiagramKind);

    private static DiagramCatalogBuilder CatalogBuilder(string root) =>
      new(new FolderRepositoryLoader(), [new FakeStateMachineReader(), new FakeClassModelReader()], [new FakeObservedPackageReader()]);

    internal static string Fixture(params string[] parts) => Path.Combine([RepoRoot(), "tests", "fixtures", "diagrams", .. parts]);

    private static string RepoRoot([CallerFilePath] string callerPath = "")
    {
      DirectoryInfo? directoryInfo = new FileInfo(callerPath).Directory;
      while (directoryInfo is not null && !File.Exists(Path.Combine(directoryInfo.FullName, "timewarp-dev-tools.slnx")))
      {
        directoryInfo = directoryInfo.Parent;
      }

      return directoryInfo?.FullName ?? throw new InvalidOperationException($"No timewarp-dev-tools.slnx above {callerPath}.");
    }
  }

  file sealed class MethodGroupReader : IDiagramModelReader
  {
    public DiagramKind DiagramKind => FakeStateMachineReader.StateMachineDiagramKind;

    public string Marker => "Guards.";

    public List<string> MethodNames { get; } = [];

    public IEnumerable<ModelReading> Read(SourceFile sourceFile)
    {
      Compilation compilation = sourceFile.Compilation.ShouldNotBeNull();
      SemanticModel semanticModel = compilation.GetSemanticModel(sourceFile.SyntaxTree);
      MemberAccessExpressionSyntax memberAccessExpressionSyntax = sourceFile.SyntaxTree.GetRoot().DescendantNodes().OfType<MemberAccessExpressionSyntax>().Single();
      IMethodSymbol? methodSymbol = semanticModel.GetSymbolInfo(memberAccessExpressionSyntax).Symbol as IMethodSymbol;
      string? name = methodSymbol is { IsStatic: true } ? methodSymbol.Name : null;
      MethodNames.Add(name ?? "unresolved");
      ImmutableArray<DiagramDiagnostic> diagnostics = name is null ? [DiagramDiagnostic.Error("Missing guard", sourceFile.RelativePath, 1)] : [];
      return [new ModelReading(DiagramKind, "door", 1, name, null, diagnostics, ImmutableDictionary<string, string>.Empty)];
    }
  }

  file sealed class FolderRepositoryLoader : IRepositoryLoader
  {
    public Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken)
    {
      string solutionPath = Directory.GetFiles(repositoryRoot, "*.slnx").Single();
      AdhocWorkspace adhocWorkspace = new();
      foreach (string projectPath in Directory.GetFiles(repositoryRoot, "*.csproj", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
      {
        ProjectInfo projectInfo = ProjectInfo.Create(ProjectId.CreateNewId(), VersionStamp.Default, Path.GetFileNameWithoutExtension(projectPath), Path.GetFileNameWithoutExtension(projectPath), LanguageNames.CSharp, filePath: projectPath, metadataReferences: [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]);
        Project project = adhocWorkspace.AddProject(projectInfo);
        foreach (string documentPath in Directory.GetFiles(Path.GetDirectoryName(projectPath)!, "*.cs", SearchOption.AllDirectories))
        {
          adhocWorkspace.AddDocument(DocumentInfo.Create(DocumentId.CreateNewId(project.Id), Path.GetFileName(documentPath), filePath: documentPath, loader: TextLoader.From(TextAndVersion.Create(SourceText.From(File.ReadAllText(documentPath)), VersionStamp.Default))));
        }
      }

      Solution solution = adhocWorkspace.CurrentSolution;
      Project modelProject = solution.Projects.Single(project => project.Name == "door-model");
      Project contractsProject = solution.Projects.Single(project => project.Name == "door-contracts");
      solution = solution.AddProjectReference(modelProject.Id, new ProjectReference(contractsProject.Id));
      return Task.FromResult(RepositoryLoad.FromSolution(solution, solutionPath, ImmutableArray<string>.Empty, adhocWorkspace));
    }
  }

  file sealed class TemporaryCopy : IDisposable
  {
    private TemporaryCopy(string root)
    {
      Root = root;
    }

    public string Root { get; }

    public static TemporaryCopy Of(string source)
    {
      string root = Path.Combine(Path.GetTempPath(), "diagrams-fixture-" + Guid.NewGuid().ToString("N"));
      foreach (string file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
      {
        string target = Path.Combine(root, Path.GetRelativePath(source, file));
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(file, target);
      }

      return new TemporaryCopy(root);
    }

    public void Dispose()
    {
      try
      {
        Directory.Delete(Root, recursive: true);
      }
      catch (IOException)
      {
      }
    }
  }
}
