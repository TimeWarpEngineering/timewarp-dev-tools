#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:project $(SourceDirectory)timewarp-dev-tools-diagrams/timewarp-dev-tools-diagrams.csproj
#:project $(TestsDirectory)timewarp-dev-tools-diagrams-test-providers/timewarp-dev-tools-diagrams-test-providers.csproj
#:project $(TestsDirectory)timewarp-dev-tools-test-support/timewarp-dev-tools-test-support.csproj
#:property PublishAot=false

#region Purpose
// Diagram readers bind methods declared in other files, on load and after live edits, moves and deletions.
#endregion

#region Design
// Fixture: tests/fixtures/diagrams/sample-repository, edited only in a temporary copy.
// CompilationRepositoryLoader reads the text and adds the references that the shared FolderRepositoryLoader
// omits. The fixture's door-model project references door-contracts. MethodGroupReader records each
// binding and returns a model even on failure so helper edits can repair it.
// TemporaryCopy repeats the one in diagram-catalog.reread.cs because each runfile compiles alone.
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
  using Microsoft.Extensions.Logging.Abstractions;
  using Microsoft.Extensions.Options;
  using TimeWarp.DevTools.Diagrams;
  using TimeWarp.DevTools.Diagrams.Catalog;
  using TimeWarp.DevTools.Diagrams.Reading;
  using TimeWarp.DevTools.Diagrams.TestProviders;
  using TimeWarp.DevTools.RepoExplorer.Loading;
  using static TimeWarp.DevTools.TestSupport.TestRepository;

  [TestTag("Diagrams")]
  [Timeout(120_000)]
  public class Compilation_Given_
  {
    private const string MachinePath = "source/door-model/door-machine.cs";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Compilation_Given_>();

    public static async Task ProjectCompilation_Should_BindSiblingMethodGroupsOnLoadAndEdit()
    {
      using TemporaryCopy temporaryCopy = TemporaryCopy.Of(Fixture("sample-repository"));
      string machineFile = Path.Combine(temporaryCopy.Root, MachinePath);
      string helperFile = Path.Combine(Path.GetDirectoryName(machineFile)!, "guards.cs");
      await File.WriteAllTextAsync(helperFile, "static class Guards { public static bool Open() => true; }");
      await File.WriteAllTextAsync(machineFile, "class Door { System.Func<bool> Guard = Guards.Open; }");
      MethodGroupReader methodGroupReader = new();
      DiagramCatalogBuilder diagramCatalogBuilder = new(new CompilationRepositoryLoader(), [methodGroupReader], []);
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
      DiagramCatalogBuilder diagramCatalogBuilder = new(new CompilationRepositoryLoader(), [methodGroupReader], []);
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
      DiagramCatalogBuilder diagramCatalogBuilder = new(new CompilationRepositoryLoader(), [methodGroupReader], []);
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

    public static async Task HelperFolderRename_Should_RefreshTheCompilationAcrossMoveAndRestore()
    {
      using TemporaryCopy temporaryCopy = TemporaryCopy.Of(Fixture("sample-repository"));
      string machineFile = Path.Combine(temporaryCopy.Root, MachinePath);
      string helperFolder = Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(machineFile)!, "helpers")).FullName;
      string outsideFolder = Path.Combine(temporaryCopy.Root, "helpers-moved");
      await File.WriteAllTextAsync(Path.Combine(helperFolder, "guards.cs"), "static class Guards { public static bool Open() => true; }");
      await File.WriteAllTextAsync(machineFile, "class Door { System.Func<bool> Guard = Guards.Open; }");
      using DiagramWorkspace diagramWorkspace = new
      (
        Options.Create(new DiagramsOptions { RepositoryRoot = temporaryCopy.Root, DebounceMilliseconds = 50 }),
        new DiagramCatalogBuilder(new CompilationRepositoryLoader(), [new MethodGroupReader()], []),
        NullLogger<DiagramWorkspace>.Instance
      );
      Machine((await diagramWorkspace.GetAsync()).DiagramCatalog!).IsStale.ShouldBeFalse();
      TaskCompletionSource staleTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      TaskCompletionSource restoredTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      diagramWorkspace.CatalogChanged += diagramCatalogResult =>
      {
        if (Machine(diagramCatalogResult.DiagramCatalog!).IsStale)
        {
          staleTaskCompletionSource.TrySetResult();
        }
        else if (staleTaskCompletionSource.Task.IsCompleted)
        {
          restoredTaskCompletionSource.TrySetResult();
        }
      };

      Directory.Move(helperFolder, outsideFolder);
      await staleTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(20));
      Directory.Move(outsideFolder, helperFolder);
      await restoredTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(20));
    }

    private static DiagramEntry Machine(DiagramCatalog diagramCatalog) =>
      diagramCatalog.Entries.Single(diagramEntry => diagramEntry.DiagramKind == FakeStateMachineReader.StateMachineDiagramKind);

    private static string Fixture(string name) => Path.Combine(RepoRoot(), "tests", "fixtures", "diagrams", name);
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

  file sealed class CompilationRepositoryLoader : IRepositoryLoader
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
