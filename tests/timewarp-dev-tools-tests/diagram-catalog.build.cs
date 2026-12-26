#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:project $(SourceDirectory)timewarp-dev-tools-diagrams/timewarp-dev-tools-diagrams.csproj
#:project $(TestsDirectory)timewarp-dev-tools-diagrams-test-providers/timewarp-dev-tools-diagrams-test-providers.csproj
#:property PublishAot=false

#region Purpose
// DiagramCatalogBuilder.BuildAsync groups the entries the registered providers return by kind, in kind
// order, reports whether any model diagram was found, and skips build output and hidden folders.
// Reader failures and dependency edits exercise the same readers during initial load and live reload.
#endregion

#region Design
// Fixture: tests/fixtures/diagrams. The platform ships no reader and must not reference a domain
// package, so the catalog is built from the fake providers in
// tests/timewarp-dev-tools-diagrams-test-providers. Their reading of a model is not what is tested
// here; the real readers are tested in the domain repositories' provider packages. The tests use
// FolderRepositoryLoader, an AdhocWorkspace over a folder's .cs and .csproj files, so they need no
// restore or design-time build; diagrams-plugin.render.cs covers the real MSBuildWorkspace loader.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace DiagramCatalogBuild_
{
  using System.Collections.Immutable;
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.Text;
  using Microsoft.Extensions.Logging.Abstractions;
  using Microsoft.Extensions.Options;
  using TimeWarp.DevTools.Diagrams;
  using TimeWarp.DevTools.Diagrams.Catalog;
  using TimeWarp.DevTools.Diagrams.Reading;
  using TimeWarp.DevTools.Diagrams.TestProviders;
  using TimeWarp.DevTools.RepoExplorer.Loading;

  [TestTag("Diagrams")]
  [Timeout(120_000)]
  public class Build_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<Build_Given_>();

    private const string MachinePath = "source/door-model/door-machine.cs";

    private static DiagramEntry Machine(DiagramCatalog diagramCatalog) =>
      diagramCatalog.Entries.Single(diagramEntry => diagramEntry.DiagramKind == FakeStateMachineReader.StateMachineDiagramKind);

    public static async Task DependencyEdit_Should_ReloadOnlyItsModelsAndRecoverFromReaderFailure()
    {
      using TemporaryCopy temporaryCopy = TemporaryCopy.Of(Fixture("sample-repository"));
      string profile = Path.Combine(temporaryCopy.Root, "profile.txt");
      await File.WriteAllTextAsync(profile, "before");
      DiagramCatalogBuilder diagramCatalogBuilder = new(new FolderRepositoryLoader(), [new ProfileReader(profile), new FakeClassModelReader()], []);
      using DiagramWorkspace diagramWorkspace = new
      (
        Options.Create(new DiagramsOptions { RepositoryRoot = temporaryCopy.Root, DebounceMilliseconds = 50 }),
        diagramCatalogBuilder,
        NullLogger<DiagramWorkspace>.Instance
      );
      DiagramCatalog initialDiagramCatalog = (await diagramWorkspace.GetAsync()).DiagramCatalog!;
      Machine(initialDiagramCatalog).Svg.ShouldBe("before");
      TaskCompletionSource<DiagramCatalog> changedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      diagramWorkspace.CatalogChanged += diagramCatalogResult =>
      {
        if (diagramCatalogResult.DiagramCatalog is DiagramCatalog diagramCatalog && Machine(diagramCatalog).IsStale)
        {
          changedTaskCompletionSource.TrySetResult(diagramCatalog);
        }
      };

      await File.WriteAllTextAsync(profile, "broken");
      DiagramCatalog staleDiagramCatalog = await changedTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(20));
      Machine(staleDiagramCatalog).Svg.ShouldBe("before");
      Machine(staleDiagramCatalog).Diagnostics.ShouldHaveSingleItem().RelativePath.ShouldBe(MachinePath);
      diagramWorkspace.Dispose();
      await File.WriteAllTextAsync(profile, "after");
      DiagramCatalog repairedDiagramCatalog = diagramCatalogBuilder.Reread(staleDiagramCatalog, profile, 3);
      Machine(repairedDiagramCatalog).Svg.ShouldBe("after");
      Machine(repairedDiagramCatalog).HasErrors.ShouldBeFalse();
      DiagramEntry unrelatedDiagramEntry = initialDiagramCatalog.Entries.Single(diagramEntry => diagramEntry.DiagramKind == FakeClassModelReader.ClassModelDiagramKind);
      repairedDiagramCatalog.Find(unrelatedDiagramEntry.Id).ShouldBeSameAs(unrelatedDiagramEntry);
    }

    private sealed class ProfileReader(string profile) : IDiagramModelReader
    {
      public string Marker => "Machine.Named";

      public IEnumerable<ModelReading> Read(SourceFile sourceFile)
      {
        string text = File.ReadAllText(profile);
        if (text == "broken")
        {
          throw new InvalidOperationException("Invalid profile");
        }

        yield return new FakeStateMachineReader().Read(sourceFile).Single() with { Svg = text, DependencyPaths = ["profile.txt"] };
      }
    }

    public static async Task ReaderFailures_Should_ReportBothFilesAndContinueWithOtherReaders()
    {
      FailingReader failingReader = new();
      DiagramCatalogBuilder diagramCatalogBuilder = new(new FolderRepositoryLoader(),
        [failingReader, new FakeStateMachineReader()], [failingReader, new FakeObservedPackageReader()]);
      DiagramCatalog diagramCatalog = (await diagramCatalogBuilder.BuildAsync(Fixture("sample-repository"), 1, CancellationToken.None)).DiagramCatalog!;
      Machine(diagramCatalog).Svg.ShouldNotBeNull();
      diagramCatalog.Entries.ShouldContain(diagramEntry => diagramEntry.DiagramKind == FakeObservedPackageReader.ObservedPackageDiagramKind);
      diagramCatalog.Entries.Where(diagramEntry => diagramEntry.HasErrors).Select(diagramEntry => diagramEntry.Diagnostics.Single().RelativePath)
        .ShouldBe([MachinePath, "sample-repository.slnx"], ignoreOrder: true);
    }

    public static async Task ReaderCancellation_Should_Propagate()
    {
      DiagramCatalogBuilder diagramCatalogBuilder = new(new FolderRepositoryLoader(), [new FailingReader(cancel: true)], []);
      await Should.ThrowAsync<OperationCanceledException>(() => diagramCatalogBuilder.BuildAsync(Fixture("sample-repository"), 1, CancellationToken.None));
    }

    private sealed class FailingReader(bool cancel = false) : IDiagramModelReader, ISolutionDiagramReader
    {
      public string Marker => "Machine.Named";

      public IEnumerable<ModelReading> Read(SolutionFile solutionFile) => throw new InvalidOperationException("Solution reader failed");

      public IEnumerable<ModelReading> Read(SourceFile sourceFile)
      {
        if (cancel)
        {
          throw new OperationCanceledException();
        }

        yield return new FakeStateMachineReader().Read(sourceFile).Single();
        throw new InvalidOperationException("Model reader failed");
      }
    }

    public static async Task SampleRepository_Should_ListEveryKind()
    {
      DiagramCatalog diagramCatalog = await BuildAsync(Fixture("sample-repository"));

      diagramCatalog.HasModelDiagrams.ShouldBeTrue();
      diagramCatalog.Groups().Select(grouping => grouping.Key).ShouldBe([FakeObservedPackageReader.ObservedPackageDiagramKind, FakeStateMachineReader.StateMachineDiagramKind, FakeClassModelReader.ClassModelDiagramKind]);
      diagramCatalog.Entries.Select(diagramEntry => diagramEntry.Id).ShouldBe
      (
        ["observed-package:sample-repository.slnx:Observed packages", "class-model:source/door-model/door-class-model.cs:door-parts", "state-machine:source/door-model/door-machine.cs:door"],
        ignoreOrder: true
      );
      diagramCatalog.Entries.ShouldAllBe(diagramEntry => diagramEntry.Svg != null && !diagramEntry.IsStale);
    }

    public static async Task PlainRepository_Should_HaveOnlyThePackageDiagram()
    {
      DiagramCatalog diagramCatalog = await BuildAsync(Fixture("plain-repository"));

      diagramCatalog.HasModelDiagrams.ShouldBeFalse();
      diagramCatalog.Entries.ShouldHaveSingleItem().DiagramKind.ShouldBe(FakeObservedPackageReader.ObservedPackageDiagramKind);
    }

    public static async Task SolutionDiagram_Should_BeMarkedAndPointAtTheSolutionFile()
    {
      DiagramCatalog diagramCatalog = await BuildAsync(Fixture("sample-repository"));

      DiagramEntry diagramEntry = diagramCatalog.Entries.Single(solutionDiagramEntry => solutionDiagramEntry.IsSolutionDiagram);
      diagramEntry.DiagramKind.ShouldBe(FakeObservedPackageReader.ObservedPackageDiagramKind);
      diagramEntry.RelativePath.ShouldBe("sample-repository.slnx");
      diagramEntry.Elements["door-model"].ShouldBe("source/door-model/door-model.csproj:1 — door-model");
      diagramCatalog.Entries.Count(solutionDiagramEntry => solutionDiagramEntry.IsSolutionDiagram).ShouldBe(1);
    }

    public static async Task NoProviders_Should_ListNothing()
    {
      DiagramCatalogBuilder diagramCatalogBuilder = new(new FolderRepositoryLoader(), [], []);

      DiagramCatalogResult diagramCatalogResult = await diagramCatalogBuilder.BuildAsync(Fixture("sample-repository"), 1, CancellationToken.None);

      DiagramCatalog diagramCatalog = diagramCatalogResult.DiagramCatalog.ShouldNotBeNull();
      diagramCatalog.Entries.ShouldBeEmpty();
      diagramCatalog.HasModelDiagrams.ShouldBeFalse();
    }

    public static async Task ModelFilter_Should_SkipBuildOutputAndHiddenFolders()
    {
      string root = Path.Combine(Path.GetTempPath(), "repo");
      DiagramCatalogBuilder.IsModelFile(root, Path.Combine(root, "source", "a.cs")).ShouldBeTrue();
      DiagramCatalogBuilder.IsModelFile(root, Path.Combine(root, "source", "obj", "a.cs")).ShouldBeFalse();
      DiagramCatalogBuilder.IsModelFile(root, Path.Combine(root, "source", "bin", "a.cs")).ShouldBeFalse();
      DiagramCatalogBuilder.IsModelFile(root, Path.Combine(root, ".git", "a.cs")).ShouldBeFalse();
      DiagramCatalogBuilder.IsModelFile(root, Path.Combine(root, "source", "a.csproj")).ShouldBeFalse();
      DiagramCatalogBuilder.IsModelFile(root, Path.Combine(Path.GetTempPath(), "elsewhere.cs")).ShouldBeFalse();
      await Task.CompletedTask;
    }

    private static async Task<DiagramCatalog> BuildAsync(string root)
    {
      DiagramCatalogResult diagramCatalogResult = await CatalogBuilder(root).BuildAsync(root, 1, CancellationToken.None);
      diagramCatalogResult.Message.ShouldBeNull();
      return diagramCatalogResult.DiagramCatalog.ShouldNotBeNull();
    }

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

  file sealed class FolderRepositoryLoader : IRepositoryLoader
  {
    public Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken)
    {
      string solutionPath = Directory.GetFiles(repositoryRoot, "*.slnx").Single();
      AdhocWorkspace adhocWorkspace = new();
      foreach (string projectPath in Directory.GetFiles(repositoryRoot, "*.csproj", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
      {
        ProjectInfo projectInfo = ProjectInfo.Create(ProjectId.CreateNewId(), VersionStamp.Default, Path.GetFileNameWithoutExtension(projectPath), Path.GetFileNameWithoutExtension(projectPath), LanguageNames.CSharp, filePath: projectPath);
        Project project = adhocWorkspace.AddProject(projectInfo);
        foreach (string documentPath in Directory.GetFiles(Path.GetDirectoryName(projectPath)!, "*.cs", SearchOption.AllDirectories))
        {
          adhocWorkspace.AddDocument(DocumentInfo.Create(DocumentId.CreateNewId(project.Id), Path.GetFileName(documentPath), filePath: documentPath, loader: TextLoader.From(TextAndVersion.Create(SourceText.From(""), VersionStamp.Default))));
        }
      }

      return Task.FromResult(RepositoryLoad.FromSolution(adhocWorkspace.CurrentSolution, solutionPath, ImmutableArray<string>.Empty, adhocWorkspace));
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
