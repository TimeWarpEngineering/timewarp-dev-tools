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
// dependency ring.
// The unreadable-file test holds the file with FileShare.None and, off Windows, clears its mode, so
// the re-read throws; when the read still succeeds (root), there is no failed read to check.
// RaiseError exercises the watcher without exhausting host filesystem limits.
// The live-reload test runs DiagramWorkspace with a short debounce and waits for CatalogChanged.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace DiagramCatalog_
{
  using System.Collections.Immutable;
  using System.Reflection;
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.Text;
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

    public static async Task FolderRename_Should_ReplaceNestedModelsAndIgnoreSiblingProjects()
    {
      using TemporaryCopy temporaryCopy = TemporaryCopy.Of(Fixture("sample-repository"));
      string machine = Path.Combine(temporaryCopy.Root, MachinePath);
      string project = Path.GetDirectoryName(machine)!;
      string oldFolder = Path.Combine(project, "old");
      string newFolder = Path.Combine(project, "new");
      Directory.CreateDirectory(Path.Combine(oldFolder, "nested"));
      File.Move(machine, Path.Combine(oldFolder, "nested", "door.cs"));
      using DiagramWorkspace diagramWorkspace = Workspace(temporaryCopy.Root, new FolderRepositoryLoader());
      DiagramCatalog initialDiagramCatalog = (await diagramWorkspace.GetAsync()).DiagramCatalog!;
      TaskCompletionSource<DiagramCatalog> renamedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      string moved = Path.Combine(newFolder, "nested", "door.cs");
      diagramWorkspace.CatalogChanged += diagramCatalogResult =>
      {
        if (diagramCatalogResult.DiagramCatalog!.Entries.Any(diagramEntry => diagramEntry.FilePath == moved))
        {
          renamedTaskCompletionSource.TrySetResult(diagramCatalogResult.DiagramCatalog);
        }
      };

      Directory.Move(oldFolder, newFolder);
      DiagramCatalog diagramCatalog = await renamedTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(20));
      Machine(diagramCatalog).FilePath.ShouldBe(moved);
      diagramCatalog.Entries.Length.ShouldBe(initialDiagramCatalog.Entries.Length);

      TaskCompletionSource<DiagramCatalog> editedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      diagramWorkspace.CatalogChanged += diagramCatalogResult =>
      {
        if (diagramCatalogResult.DiagramCatalog!.Entries.Any(diagramEntry => diagramEntry.FilePath == moved
          && diagramEntry.Source?.Contains("edited after move", StringComparison.Ordinal) == true))
        {
          editedTaskCompletionSource.TrySetResult(diagramCatalogResult.DiagramCatalog);
        }
      };
      await File.AppendAllTextAsync(moved, "\n// edited after move\n");
      DiagramCatalog editedDiagramCatalog = await editedTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(20));
      Machine(editedDiagramCatalog).FilePath.ShouldBe(moved);
      editedDiagramCatalog.Entries.Length.ShouldBe(initialDiagramCatalog.Entries.Length);

      string sibling = Directory.CreateDirectory(project + "-other").FullName;
      string outside = Path.Combine(sibling, "copy.cs");
      File.Copy(moved, outside);
      CatalogBuilder(temporaryCopy.Root).Reread(diagramCatalog, outside, diagramCatalog.Version + 1).ShouldBeSameAs(diagramCatalog);
      TaskCompletionSource<DiagramCatalog> addedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      diagramWorkspace.CatalogChanged += diagramCatalogResult =>
      {
        if (diagramCatalogResult.DiagramCatalog!.Entries.Any(diagramEntry => diagramEntry.FilePath == machine))
        {
          addedTaskCompletionSource.TrySetResult(diagramCatalogResult.DiagramCatalog);
        }
      };
      File.Copy(moved, machine);
      DiagramCatalog changedDiagramCatalog = await addedTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(20));
      changedDiagramCatalog.Entries.Length.ShouldBe(initialDiagramCatalog.Entries.Length + 1);
      changedDiagramCatalog.Entries.ShouldNotContain(diagramEntry => diagramEntry.FilePath == outside);
    }

    public static async Task ProjectRename_Should_RebuildProjectPathsAndMoveModelsOnce()
    {
      using TemporaryCopy temporaryCopy = TemporaryCopy.Of(Fixture("sample-repository"));
      using DiagramWorkspace diagramWorkspace = Workspace(temporaryCopy.Root, new FolderRepositoryLoader());
      DiagramCatalog initialDiagramCatalog = (await diagramWorkspace.GetAsync()).DiagramCatalog!;
      string solution = Directory.GetFiles(temporaryCopy.Root, "*.slnx").Single();
      string text = await File.ReadAllTextAsync(solution);
      string oldFolder = Path.GetDirectoryName(Path.Combine(temporaryCopy.Root, MachinePath))!;
      string newFolder = oldFolder + "-moved";
      string project = Path.Combine(newFolder, "door-model.csproj");
      TaskCompletionSource<DiagramCatalog> movedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      diagramWorkspace.CatalogChanged += diagramCatalogResult =>
      {
        if (diagramCatalogResult.DiagramCatalog?.ProjectPaths.Contains(project) == true)
        {
          movedTaskCompletionSource.TrySetResult(diagramCatalogResult.DiagramCatalog);
        }
      };

      Directory.Move(oldFolder, newFolder);
      await File.WriteAllTextAsync(solution, text.Replace("source/door-model/", "source/door-model-moved/", StringComparison.Ordinal));
      DiagramCatalog movedDiagramCatalog = await movedTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(20));
      movedDiagramCatalog.ProjectPaths.ShouldNotContain(Path.Combine(oldFolder, "door-model.csproj"));
      Machine(movedDiagramCatalog).FilePath.ShouldBe(Path.Combine(newFolder, "door-machine.cs"));
      movedDiagramCatalog.Entries.Length.ShouldBe(initialDiagramCatalog.Entries.Length);
    }

    public static async Task BrokenSolution_Should_ReloadAutomaticallyAfterRepair()
    {
      using TemporaryCopy temporaryCopy = TemporaryCopy.Of(Fixture("sample-repository"));
      string solution = Directory.GetFiles(temporaryCopy.Root, "*.slnx").Single();
      string original = await File.ReadAllTextAsync(solution);
      FolderRepositoryLoader folderRepositoryLoader = new();
      folderRepositoryLoader.BeforeLoad = () =>
      {
        if (File.ReadAllText(solution) != original)
        {
          throw new InvalidDataException("Broken solution");
        }
      };
      using DiagramWorkspace diagramWorkspace = Workspace(temporaryCopy.Root, folderRepositoryLoader);
      DiagramCatalog initialDiagramCatalog = (await diagramWorkspace.GetAsync()).DiagramCatalog!;
      TaskCompletionSource failedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      TaskCompletionSource<DiagramCatalog> repairedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      diagramWorkspace.CatalogChanged += diagramCatalogResult =>
      {
        if (diagramCatalogResult.Message?.Contains("Broken solution", StringComparison.Ordinal) == true)
        {
          failedTaskCompletionSource.TrySetResult();
        }
        else if (diagramCatalogResult.DiagramCatalog is DiagramCatalog diagramCatalog)
        {
          repairedTaskCompletionSource.TrySetResult(diagramCatalog);
        }
      };

      await File.WriteAllTextAsync(solution, "<<<<<<< HEAD");
      await failedTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(20));
      diagramWorkspace.IsWatching.ShouldBeTrue();
      await File.WriteAllTextAsync(solution, original);
      DiagramCatalog repairedDiagramCatalog = await repairedTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(20));
      repairedDiagramCatalog.Version.ShouldBeGreaterThan(initialDiagramCatalog.Version);
      Machine(repairedDiagramCatalog).Id.ShouldBe(Machine(initialDiagramCatalog).Id);
      diagramWorkspace.IsWatching.ShouldBeTrue();
    }

    public static async Task MissingSolution_Should_SkipWatchingDuringLoad()
    {
      using TemporaryCopy temporaryCopy = TemporaryCopy.Of(Fixture("sample-repository"));
      File.Delete(Directory.GetFiles(temporaryCopy.Root, "*.slnx").Single());
      FolderRepositoryLoader folderRepositoryLoader = new();
      using DiagramWorkspace diagramWorkspace = Workspace(temporaryCopy.Root, folderRepositoryLoader);
      bool? watching = null;
      folderRepositoryLoader.BeforeLoad = () => watching = diagramWorkspace.IsWatching;
      DiagramCatalogResult diagramCatalogResult = await diagramWorkspace.GetAsync();
      watching.ShouldBe(false);
      diagramCatalogResult.Message!.ShouldContain("No .slnx file");
    }

    public static async Task FirstRead_Should_QueueNewFilesAndReportWatcherFailure()
    {
      using TemporaryCopy temporaryCopy = TemporaryCopy.Of(Fixture("sample-repository"));
      FolderRepositoryLoader folderRepositoryLoader = new();
      using DiagramWorkspace diagramWorkspace = Workspace(temporaryCopy.Root, folderRepositoryLoader);
      string machine = Path.Combine(temporaryCopy.Root, MachinePath);
      string addedPath = machine + ".cs";
      folderRepositoryLoader.AfterEnumeration = () => File.Copy(machine, addedPath);
      TaskCompletionSource changedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      diagramWorkspace.CatalogChanged += diagramCatalogResult =>
      {
        if (diagramCatalogResult.DiagramCatalog!.Entries.Any(diagramEntry => diagramEntry.FilePath == addedPath))
        {
          changedTaskCompletionSource.TrySetResult();
        }
      };
      DiagramCatalog initialDiagramCatalog = (await diagramWorkspace.GetAsync()).DiagramCatalog!;
      initialDiagramCatalog.Entries.ShouldNotContain(diagramEntry => diagramEntry.FilePath == addedPath);
      await changedTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(20));

      folderRepositoryLoader.AfterEnumeration = () => RaiseError(diagramWorkspace, new IOException("startup failure"));
      DiagramCatalog failedDiagramCatalog = (await diagramWorkspace.ReloadAsync()).DiagramCatalog!;
      failedDiagramCatalog.LiveReloadMessage!.ShouldContain("startup failure");
      failedDiagramCatalog.Version.ShouldBeGreaterThan(initialDiagramCatalog.Version);
      diagramWorkspace.IsWatching.ShouldBeFalse();
    }

    public static async Task WatcherError_Should_PublishNewerWarningAndReloadAfterOverflow()
    {
      using TemporaryCopy temporaryCopy = TemporaryCopy.Of(Fixture("sample-repository"));
      using DiagramWorkspace diagramWorkspace = Workspace(temporaryCopy.Root, new FolderRepositoryLoader());
      DiagramCatalog initialDiagramCatalog = (await diagramWorkspace.GetAsync()).DiagramCatalog!;
      DiagramCatalog? warningDiagramCatalog = null;
      diagramWorkspace.CatalogChanged += diagramCatalogResult =>
      {
        if (diagramCatalogResult.DiagramCatalog?.LiveReloadMessage is not null)
        {
          warningDiagramCatalog = diagramCatalogResult.DiagramCatalog;
        }
      };
      RaiseError(diagramWorkspace, new InternalBufferOverflowException());
      warningDiagramCatalog.ShouldNotBeNull().Version.ShouldBeGreaterThan(initialDiagramCatalog.Version);
      DiagramCatalog reloadedDiagramCatalog = (await diagramWorkspace.LatestAsync(diagramWorkspace.GetAsync())).DiagramCatalog!;
      reloadedDiagramCatalog.Version.ShouldBeGreaterThan(warningDiagramCatalog.Version);
      reloadedDiagramCatalog.LiveReloadMessage.ShouldBeNull();
      diagramWorkspace.IsWatching.ShouldBeTrue();

      RaiseError(diagramWorkspace, new IOException("watch failed"));
      diagramWorkspace.IsWatching.ShouldBeFalse();
      warningDiagramCatalog.Version.ShouldBeGreaterThan(reloadedDiagramCatalog.Version);
      warningDiagramCatalog.LiveReloadMessage!.ShouldContain("watch failed");
      diagramWorkspace.LatestDiagramCatalogResult!.DiagramCatalog.ShouldBeSameAs(warningDiagramCatalog);
    }

    private static DiagramWorkspace Workspace(string root, IRepositoryLoader repositoryLoader) =>
      new(Options.Create(new DiagramsOptions { RepositoryRoot = root, DebounceMilliseconds = 50 }),
        new DiagramCatalogBuilder(repositoryLoader, [new FakeStateMachineReader()], []), NullLogger<DiagramWorkspace>.Instance);

    private static void RaiseError(DiagramWorkspace diagramWorkspace, Exception exception)
    {
      const BindingFlags WatcherBindingFlags = BindingFlags.NonPublic | BindingFlags.Instance;
      object watcher = typeof(DiagramWorkspace).GetField("FileSystemWatcher", WatcherBindingFlags)!.GetValue(diagramWorkspace)!;
      typeof(FileSystemWatcher).GetMethod("OnError", WatcherBindingFlags)!.Invoke(watcher, [new ErrorEventArgs(exception)]);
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

  file sealed class FolderRepositoryLoader : IRepositoryLoader
  {
    public Action? BeforeLoad { get; set; }
    public Action? AfterEnumeration { get; set; }

    public Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken)
    {
      BeforeLoad?.Invoke();
      string? solutionPath = Directory.GetFiles(repositoryRoot, "*.slnx").SingleOrDefault();
      if (solutionPath is null)
      {
        return Task.FromResult(RepositoryLoad.FromMessage("No .slnx file"));
      }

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

      AfterEnumeration?.Invoke();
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
