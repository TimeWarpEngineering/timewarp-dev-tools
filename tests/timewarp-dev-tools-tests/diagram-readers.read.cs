#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:project $(SourceDirectory)timewarp-dev-tools-diagrams/timewarp-dev-tools-diagrams.csproj
#:property PublishAot=false

#region Purpose
// The Diagrams readers find and draw the fixture state machine, class model and observed package
// diagram from syntax and report what they cannot read. diagram-catalog.reread.cs covers live reload.
#endregion

#region Design
// Fixture: tests/fixtures/diagrams. The reader tests parse files and inline sources directly. The
// catalog tests use FolderRepositoryLoader, an AdhocWorkspace over a folder's .cs and
// .csproj files, so they need no restore or design-time build; diagrams-plugin.render.cs covers the
// real MSBuildWorkspace loader.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace DiagramReaders_
{
  using System.Collections.Immutable;
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.Text;
  using TimeWarp.DevTools.Diagrams;
  using TimeWarp.DevTools.Diagrams.Catalog;
  using TimeWarp.DevTools.Diagrams.Reading;
  using TimeWarp.DevTools.Diagrams.Reading.ClassModels;
  using TimeWarp.DevTools.Diagrams.Reading.StateMachines;
  using TimeWarp.DevTools.RepoExplorer.Loading;

  [TestTag("Diagrams")]
  [Timeout(120_000)]
  public class Read_Given_
  {
    private const string MachinePath = "source/door-model/door-machine.cs";
    private const string ClassModelPath = "source/door-model/door-class-model.cs";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Read_Given_>();

    public static async Task FixtureMachine_Should_DrawItsStatesAndTransitions()
    {
      ModelReading modelReading = ReadFixture(new StateMachineReader(), MachinePath).ShouldHaveSingleItem();

      modelReading.DiagramKind.ShouldBe(DiagramKind.StateMachine);
      modelReading.Name.ShouldBe("door");
      modelReading.Line.ShouldBe(14);
      modelReading.Diagnostics.Where(diagramDiagnostic => diagramDiagnostic.IsError).ShouldBeEmpty();
      modelReading.Svg.ShouldNotBeNull();
      modelReading.Svg.ShouldStartWith("<svg");
      modelReading.Svg.ShouldContain("data-id=\"Closed\"");
      modelReading.Svg.ShouldContain("data-id=\"Opened\"");
      modelReading.Svg.ShouldContain("data-id=\"Locked\"");
      modelReading.Elements["Closed"].ShouldBe("source/door-model/door-machine.cs:16 — Closed");
      modelReading.Elements["Opened"].ShouldBe("source/door-model/door-machine.cs:21 — Opened");
      await Task.CompletedTask;
    }

    public static async Task FixtureMachine_Should_HaveMermaidText()
    {
      string? mermaid = ReadFixture(new StateMachineReader(), MachinePath).ShouldHaveSingleItem().Mermaid;

      mermaid.ShouldNotBeNull();
      mermaid.ShouldContain("stateDiagram-v2");
      mermaid.ShouldContain("[*] --> Closed");
      mermaid.ShouldContain("Closed --> Opened : OpenDoor");
      mermaid.ShouldContain("Closed --> Locked : LockDoor [log.CanLock]");
      mermaid.ShouldContain("Closed : CloseDoor / refuse");
      mermaid.ShouldContain("Opened : entry / log.Add(\"opened\")");
      await Task.CompletedTask;
    }

    public static async Task MachineWithUndeclaredTarget_Should_BeAnErrorWithoutADrawing()
    {
      ModelReading modelReading = ReadSource(new StateMachineReader(), """
        static class M
        {
          static object D() =>
            Machine.Named<S, C>("broken")
              .Initial(S.A)
              .State(S.A)
                .On<Go>().GoTo(S.Nowhere).Done()
                .Done()
              .Build();
        }
        """).ShouldHaveSingleItem();

      modelReading.Name.ShouldBe("broken");
      modelReading.Svg.ShouldBeNull();
      DiagramDiagnostic diagramDiagnostic = modelReading.Diagnostics.ShouldHaveSingleItem();
      diagramDiagnostic.IsError.ShouldBeTrue();
      diagramDiagnostic.Message.ShouldContain("goes to Nowhere");
      diagramDiagnostic.Line.ShouldBe(7);
      diagramDiagnostic.Reference.ShouldBe($"inline.cs:7 — {diagramDiagnostic.Message}");
      await Task.CompletedTask;
    }

    public static async Task MachineWithoutInitial_Should_BeAnError()
    {
      ModelReading modelReading = ReadSource(new StateMachineReader(), """
        static class M
        {
          static object D() => Machine.Named<S, C>("no-start").State(S.A).Done().Build();
        }
        """).ShouldHaveSingleItem();

      modelReading.Svg.ShouldBeNull();
      modelReading.Diagnostics.ShouldContain(diagramDiagnostic => diagramDiagnostic.IsError && diagramDiagnostic.Message.Contains("no Initial", StringComparison.Ordinal));
      await Task.CompletedTask;
    }

    public static async Task MachineWithComputedName_Should_SayItCannotBeRead()
    {
      ModelReading modelReading = ReadSource(new StateMachineReader(), """
        static class M
        {
          static object D() => Machine.Named<S, C>(NameOf()).Initial(S.A).State(S.A).Done().Build();
        }
        """).ShouldHaveSingleItem();

      modelReading.Svg.ShouldBeNull();
      modelReading.Diagnostics.ShouldContain(diagramDiagnostic => diagramDiagnostic.IsError && diagramDiagnostic.Message.Contains("not a constant", StringComparison.Ordinal));
      await Task.CompletedTask;
    }

    public static async Task MachineWithLambdaStatesAndChoice_Should_Draw()
    {
      ModelReading modelReading = ReadSource(new StateMachineReader(), """
        static class M
        {
          static object D() =>
            Machine.Named<S, C>("nested")
              .Initial(S.Idle)
              .State(S.Idle, static idle => idle.On<Start>().GoToChoice("pick").Done())
              .State(S.Busy, static busy => busy
                .Initial(S.Working)
                .State(S.Working, static working => working.OnCompletion().GoTo(S.Idle).Done())
                .Final(S.Finished))
              .Choice("pick")
                .When(static (c, _) => c.Ready, S.Busy)
                .Else(S.Idle)
                .Done()
              .Build();
        }
        """).ShouldHaveSingleItem();

      modelReading.Diagnostics.Where(diagramDiagnostic => diagramDiagnostic.IsError).ShouldBeEmpty();
      modelReading.Svg.ShouldNotBeNull();
      modelReading.Svg.ShouldContain("data-id=\"Working\"");
      modelReading.Mermaid.ShouldNotBeNull();
      modelReading.Mermaid.ShouldContain("state Busy {");
      modelReading.Mermaid.ShouldContain("Idle --> pick : Start");
      modelReading.Mermaid.ShouldContain("pick --> Busy : [c.Ready]");
      modelReading.Mermaid.ShouldContain("Finished --> [*]");
      await Task.CompletedTask;
    }

    public static async Task FixtureClassModel_Should_DrawThroughRamani()
    {
      ModelReading modelReading = ReadFixture(new ClassModelReader(), ClassModelPath).ShouldHaveSingleItem();

      modelReading.DiagramKind.ShouldBe(DiagramKind.ClassModel);
      modelReading.Name.ShouldBe("door-parts");
      modelReading.Diagnostics.Where(diagramDiagnostic => diagramDiagnostic.IsError).ShouldBeEmpty();
      modelReading.Svg.ShouldNotBeNull();
      modelReading.Svg.ShouldContain("SmartLock");
      modelReading.Svg.ShouldContain("Finish");
      modelReading.Svg.ShouldContain("Firmware");
      modelReading.Mermaid.ShouldBeNull();
      modelReading.Elements["Door"].ShouldBe("source/door-model/door-class-model.cs:18 — Door");
      modelReading.Elements.Keys.ShouldBe(["Door", "Finish", "Lock", "SmartLock"], ignoreOrder: true);
      await Task.CompletedTask;
    }

    public static async Task ClassModelRamaniRejects_Should_BeAnErrorAtBuild()
    {
      ModelReading modelReading = ReadSource(new ClassModelReader(), """
        static class M
        {
          static object D() =>
            ClassModel.Named("bad")
              .Class("A", static a => a.Attribute("Name", "string"))
              .Generalization("A", "Ghost")
              .Build();
        }
        """).ShouldHaveSingleItem();

      modelReading.Svg.ShouldBeNull();
      DiagramDiagnostic diagramDiagnostic = modelReading.Diagnostics.Single(diagnostic => diagnostic.IsError);
      diagramDiagnostic.Message.ShouldStartWith("Ramani: ");
      diagramDiagnostic.Line.ShouldBe(7);
      await Task.CompletedTask;
    }

    public static async Task ClassModelTypedOperationAndStereotype_Should_DrawTheSignatureAndNoteTheStereotype()
    {
      ModelReading modelReading = ReadSource(new ClassModelReader(), """
        static class M
        {
          static object D() =>
            ClassModel.Named("ops")
              .Class("Account", static account => account
                .Attribute("Balance", "decimal")
                .Apply(new Audited())
                .Operation<Account>("Deposit", static deposit => deposit
                  .Parameter("amount", "decimal")
                  .Returns("decimal")
                  .Pre("positive", static (a) => true)))
              .Build();
        }
        """).ShouldHaveSingleItem();

      modelReading.Diagnostics.Where(diagramDiagnostic => diagramDiagnostic.IsError).ShouldBeEmpty();
      modelReading.Svg.ShouldNotBeNull();
      modelReading.Svg.ShouldContain("Deposit");
      modelReading.Diagnostics.ShouldContain(diagramDiagnostic => diagramDiagnostic.DiagramDiagnosticSeverity == DiagramDiagnosticSeverity.Info && diagramDiagnostic.Line == 7);
      await Task.CompletedTask;
    }

    public static async Task ChainWithSyntaxErrorInside_Should_ReportTheCompilerError()
    {
      ModelReading modelReading = ReadSource(new StateMachineReader(), """
        static class M
        {
          static object D() => Machine.Named<S, C>("typo").Initial(S.A).State(S.A).On<Go>().When(static (c, _) => c.).GoTo(S.A).Done().Done().Build();
        }
        """).ShouldHaveSingleItem();

      modelReading.Svg.ShouldBeNull();
      modelReading.Diagnostics.ShouldContain(diagramDiagnostic => diagramDiagnostic.IsError && diagramDiagnostic.Message.StartsWith("CS", StringComparison.Ordinal));
      await Task.CompletedTask;
    }

    public static async Task FixtureSolution_Should_DrawTheObservedPackageDiagram()
    {
      string root = Fixture("sample-repository");
      string[] projects = [Path.Combine(root, "source", "door-contracts", "door-contracts.csproj"), Path.Combine(root, "source", "door-model", "door-model.csproj")];

      DiagramEntry diagramEntry = ObservedPackageReader.Read(root, Path.Combine(root, "sample-repository.slnx"), projects);

      diagramEntry.DiagramKind.ShouldBe(DiagramKind.ObservedPackage);
      diagramEntry.HasErrors.ShouldBeFalse(string.Join("; ", diagramEntry.Diagnostics));
      diagramEntry.Svg.ShouldNotBeNull();
      diagramEntry.Svg.ShouldContain("door-model");
      diagramEntry.Svg.ShouldContain("door-contracts");
      diagramEntry.Elements["door-model"].ShouldBe("source/door-model/door-model.csproj:1 — door-model");
      diagramEntry.Source.ShouldNotBeNull();
      diagramEntry.Source.ShouldContain("door-model.csproj");
      await Task.CompletedTask;
    }

    public static async Task SampleRepository_Should_ListEveryKind()
    {
      DiagramCatalog diagramCatalog = await BuildAsync(Fixture("sample-repository"));

      diagramCatalog.HasRamaniModels.ShouldBeTrue();
      diagramCatalog.Groups().Select(group => group.Key).ShouldBe([DiagramKind.ObservedPackage, DiagramKind.StateMachine, DiagramKind.ClassModel]);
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

      diagramCatalog.HasRamaniModels.ShouldBeFalse();
      diagramCatalog.Entries.ShouldHaveSingleItem().DiagramKind.ShouldBe(DiagramKind.ObservedPackage);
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
      new(new FolderRepositoryLoader(), [new StateMachineReader(), new ClassModelReader()]);

    private static IEnumerable<ModelReading> ReadFixture(IDiagramModelReader diagramModelReader, string relativePath)
    {
      string root = Fixture("sample-repository");
      string filePath = Path.Combine(root, relativePath);
      return diagramModelReader.Read(new SourceFile(filePath, relativePath, File.ReadAllText(filePath)));
    }

    private static IEnumerable<ModelReading> ReadSource(IDiagramModelReader diagramModelReader, string text) =>
      diagramModelReader.Read(new SourceFile("/inline.cs", "inline.cs", text));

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
}
