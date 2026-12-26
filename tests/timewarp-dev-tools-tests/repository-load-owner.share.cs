#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:project $(SourceDirectory)timewarp-dev-tools-diagrams/timewarp-dev-tools-diagrams.csproj
#:property PublishAot=false

#region Purpose
// Verify that the two plugins share a solution and release it safely across replacements.
#endregion

#region Design
// Count opens and disposals around real plugin services with an empty in-memory Roslyn solution.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace RepositoryLoadOwnerShare_
{
  using Microsoft.CodeAnalysis;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.Hosting;
  using TimeWarp.DevTools.Diagrams;
  using TimeWarp.DevTools.Diagrams.Catalog;
  using TimeWarp.DevTools.RepoExplorer;
  using TimeWarp.DevTools.RepoExplorer.Loading;

  [TestTag("Diagrams")]
  public class Share_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<Share_Given_>();

    public static Task CatalogThenMap_Should_ShareOnceAndReleaseReplacements() => ReadBothAsync(true);

    public static Task MapThenCatalog_Should_ShareOnceAndReleaseReplacements() => ReadBothAsync(false);

    private static async Task ReadBothAsync(bool catalogFirst)
    {
      string root = AppContext.BaseDirectory;
      string other = Path.GetTempPath();
      FileRepositoryLoader fileRepositoryLoader = new();
      HostApplicationBuilder hostApplicationBuilder = Host.CreateApplicationBuilder();
      hostApplicationBuilder.Services.AddSingleton<IRepositoryLoader>(fileRepositoryLoader);
      new RepoExplorerPlugin(root).ConfigureServices(hostApplicationBuilder.Services);
      new DiagramsPlugin(root).ConfigureServices(hostApplicationBuilder.Services);
      using IHost host = hostApplicationBuilder.Build();
      DiagramWorkspace diagramWorkspace = host.Services.GetRequiredService<DiagramWorkspace>();
      RepositoryExplorer repositoryExplorer = host.Services.GetRequiredService<RepositoryExplorer>();

      if (catalogFirst)
      {
        (await diagramWorkspace.GetAsync()).DiagramCatalog.ShouldNotBeNull();
        fileRepositoryLoader.Disposals.ShouldBe(0);
        (await repositoryExplorer.GetAsync()).RepositoryMap.ShouldNotBeNull();
      }
      else
      {
        (await repositoryExplorer.GetAsync()).RepositoryMap.ShouldNotBeNull();
        fileRepositoryLoader.Disposals.ShouldBe(0);
        (await diagramWorkspace.GetAsync()).DiagramCatalog.ShouldNotBeNull();
      }

      fileRepositoryLoader.Loads.ShouldBe(1);
      fileRepositoryLoader.Disposals.ShouldBe(1);

      (await repositoryExplorer.ReloadAsync()).RepositoryMap.ShouldNotBeNull();
      fileRepositoryLoader.Loads.ShouldBe(2);
      fileRepositoryLoader.Disposals.ShouldBe(2);
      (await diagramWorkspace.OpenAsync(other)).DiagramCatalog.ShouldNotBeNull();
      fileRepositoryLoader.Loads.ShouldBe(3);
      fileRepositoryLoader.Disposals.ShouldBe(3);
      repositoryExplorer.RepositoryRoot.ShouldBe(root);
      (await diagramWorkspace.ReloadAsync()).DiagramCatalog.ShouldNotBeNull();
      fileRepositoryLoader.Loads.ShouldBe(4);
      fileRepositoryLoader.Disposals.ShouldBe(4);
      await repositoryExplorer.OpenAsync(null);
      diagramWorkspace.RepositoryRoot.ShouldBe(other);
    }

    public static Task FileAddedAfterMap_Should_BeVisibleToFirstCatalogRead() =>
      AssertFreshReadAsync("Added.cs", "class Added {}");

    public static Task ComponentAddedAfterCatalog_Should_BeVisibleToFirstMapRead() =>
      AssertFreshReadAsync("Added.razor", "<p>Added</p>");

    public static Task ViewAddedAfterCatalog_Should_BeVisibleToFirstMapRead() =>
      AssertFreshReadAsync("Added.cshtml", "<p>Added</p>");

    private static async Task AssertFreshReadAsync(string fileName, string contents)
    {
      DirectoryInfo directoryInfo = Directory.CreateTempSubdirectory();
      try
      {
        string root = directoryInfo.FullName;
        FileRepositoryLoader fileRepositoryLoader = new();
        using RepositoryLoadOwner repositoryLoadOwner = new(fileRepositoryLoader);
        using RepositoryLoad firstRepositoryLoad = await repositoryLoadOwner.Begin(false).LoadAsync(root, CancellationToken.None);
        firstRepositoryLoad.Diagnostics.ShouldBeEmpty();
        string path = Path.Combine(root, fileName);
        await File.WriteAllTextAsync(path, contents);
        using RepositoryLoad secondRepositoryLoad = await repositoryLoadOwner.Begin(false).LoadAsync(root, CancellationToken.None);
        secondRepositoryLoad.Diagnostics.ShouldContain(path);
        fileRepositoryLoader.Loads.ShouldBe(2);
      }
      finally
      {
        directoryInfo.Delete(true);
      }
    }

    public static async Task FileAddedDuringMap_Should_BeVisibleBeforeMapCompletes()
    {
      DirectoryInfo directoryInfo = Directory.CreateTempSubdirectory();
      TaskCompletionSource gateTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      try
      {
        string root = directoryInfo.FullName;
        FileRepositoryLoader fileRepositoryLoader = new(gateTaskCompletionSource.Task);
        using RepositoryLoadOwner repositoryLoadOwner = new(fileRepositoryLoader);
        Task<RepositoryLoad> mapTask = repositoryLoadOwner.Begin(false).LoadAsync(root, CancellationToken.None);
        string path = Path.Combine(root, "Added.cs");
        await File.WriteAllTextAsync(path, "class Added {}");
        Task<RepositoryLoad> catalogTask = repositoryLoadOwner.Begin(false).LoadAsync(root, CancellationToken.None);
        fileRepositoryLoader.Loads.ShouldBe(2);
        gateTaskCompletionSource.SetResult();
        using RepositoryLoad mapRepositoryLoad = await mapTask;
        using RepositoryLoad catalogRepositoryLoad = await catalogTask;
        mapRepositoryLoad.Diagnostics.ShouldBeEmpty();
        catalogRepositoryLoad.Diagnostics.ShouldContain(path);
      }
      finally
      {
        gateTaskCompletionSource.TrySetResult();
        directoryInfo.Delete(true);
      }
    }

    public static async Task FailedRead_Should_RetryAfterMessageAndException()
    {
      FileRepositoryLoader fileRepositoryLoader = new() { FailFirstTwo = true };
      using RepositoryLoadOwner repositoryLoadOwner = new(fileRepositoryLoader);
      string root = AppContext.BaseDirectory;
      using RepositoryLoad repositoryLoad = await repositoryLoadOwner.Begin(false).LoadAsync(root, CancellationToken.None);
      repositoryLoad.Message.ShouldNotBeNull();
      await Should.ThrowAsync<IOException>(() => repositoryLoadOwner.Begin(false).LoadAsync(root, CancellationToken.None));
      using RepositoryLoad retryRepositoryLoad = await repositoryLoadOwner.Begin(false).LoadAsync(root, CancellationToken.None);
      retryRepositoryLoad.Solution.ShouldNotBeNull();
      fileRepositoryLoader.Loads.ShouldBe(3);
    }

    public static async Task JoiningMap_Should_ReceiveCurrentAndSubsequentBuildProgress()
    {
      TaskCompletionSource gateTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      FileRepositoryLoader fileRepositoryLoader = new(gateTaskCompletionSource.Task);
      using RepositoryLoadOwner repositoryLoadOwner = new(fileRepositoryLoader);
      string root = AppContext.BaseDirectory;
      Task<RepositoryLoad> catalogTask = repositoryLoadOwner.Begin(false).LoadAsync(root, CancellationToken.None);
      RecordingProgress recordingProgress = new();
      Task<RepositoryLoad> mapTask = repositoryLoadOwner.Begin(false).LoadAsync(root, recordingProgress, CancellationToken.None);
      recordingProgress.Reports.Single().ShouldBe(RepositoryLoadProgress.Started(RepositoryLoadStage.DesignTimeBuild));
      gateTaskCompletionSource.SetResult();
      using RepositoryLoad catalogRepositoryLoad = await catalogTask;
      using RepositoryLoad mapRepositoryLoad = await mapTask;
      mapRepositoryLoad.Solution.ShouldBeSameAs(catalogRepositoryLoad.Solution);
      recordingProgress.Reports.Count.ShouldBe(2);
      recordingProgress.Reports[1].ShouldBe(RepositoryLoadProgress.Finished(RepositoryLoadStage.DesignTimeBuild));
      fileRepositoryLoader.Loads.ShouldBe(1);
    }

    public static async Task ReloadDuringLoad_Should_RetireThePendingReadAfterBothReadersFinish()
    {
      TaskCompletionSource gateTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      FileRepositoryLoader fileRepositoryLoader = new(gateTaskCompletionSource.Task);
      using RepositoryLoadOwner repositoryLoadOwner = new(fileRepositoryLoader);
      string root = AppContext.BaseDirectory;
      Task<RepositoryLoad> mapTask = repositoryLoadOwner.Begin(replace: false).LoadAsync(root, CancellationToken.None);
      Task<RepositoryLoad> catalogTask = repositoryLoadOwner.Begin(replace: false).LoadAsync(root, CancellationToken.None);
      fileRepositoryLoader.Loads.ShouldBe(1);
      Task<RepositoryLoad> reloadTask = repositoryLoadOwner.Begin(replace: true).LoadAsync(root, CancellationToken.None);
      fileRepositoryLoader.Loads.ShouldBe(2);
      gateTaskCompletionSource.SetResult();

      using RepositoryLoad mapRepositoryLoad = await mapTask;
      using RepositoryLoad catalogRepositoryLoad = await catalogTask;
      using RepositoryLoad newRepositoryLoad = await reloadTask;
      mapRepositoryLoad.Solution.ShouldBeSameAs(catalogRepositoryLoad.Solution);
      newRepositoryLoad.Solution.ShouldNotBeSameAs(mapRepositoryLoad.Solution);
      mapRepositoryLoad.Dispose();
      fileRepositoryLoader.Disposals.ShouldBe(0);
      catalogRepositoryLoad.Dispose();
      fileRepositoryLoader.Disposals.ShouldBe(1);
    }

    public static async Task DifferentRoots_Should_LoadSeparateSolutions()
    {
      FileRepositoryLoader fileRepositoryLoader = new();
      using RepositoryLoadOwner repositoryLoadOwner = new(fileRepositoryLoader);
      IRepositoryLoader repositoryLoader = repositoryLoadOwner.Begin(replace: false);
      using RepositoryLoad firstRepositoryLoad = await repositoryLoader.LoadAsync(AppContext.BaseDirectory, CancellationToken.None);
      using RepositoryLoad secondRepositoryLoad = await repositoryLoader.LoadAsync(Path.GetTempPath(), CancellationToken.None);
      secondRepositoryLoad.Solution.ShouldNotBeSameAs(firstRepositoryLoad.Solution);
      fileRepositoryLoader.Loads.ShouldBe(2);
    }
  }

  file sealed class RecordingProgress : IProgress<RepositoryLoadProgress>
  {
    public List<RepositoryLoadProgress> Reports { get; } = [];
    public void Report(RepositoryLoadProgress value) => Reports.Add(value);
  }

  file sealed class FileRepositoryLoader(Task? gateTask = null) : IRepositoryLoader
  {
    public bool FailFirstTwo { get; init; }
    private int LoadCount;
    private int DisposalCount;
    public int Loads => LoadCount;
    public int Disposals => DisposalCount;

    private sealed class WorkspaceOwner(AdhocWorkspace adhocWorkspace, FileRepositoryLoader fileRepositoryLoader) : IDisposable
    {
      public void Dispose()
      {
        adhocWorkspace.Dispose();
        Interlocked.Increment(ref fileRepositoryLoader.DisposalCount);
      }
    }

    public Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken) =>
      LoadAsync(repositoryRoot, null, cancellationToken);

    public async Task<RepositoryLoad> LoadAsync(string repositoryRoot, IProgress<RepositoryLoadProgress>? progress, CancellationToken cancellationToken)
    {
      int attempt = Interlocked.Increment(ref LoadCount);
      if (FailFirstTwo && attempt == 1)
      {
        return RepositoryLoad.FromMessage("No solution");
      }

      if (FailFirstTwo && attempt == 2)
      {
        throw new IOException("Cannot read solution");
      }

      progress?.Report(RepositoryLoadProgress.Started(RepositoryLoadStage.DesignTimeBuild));
      string[] files = Directory.GetFiles(repositoryRoot, "Added.*");
      await (gateTask ?? Task.CompletedTask);
      progress?.Report(RepositoryLoadProgress.Finished(RepositoryLoadStage.DesignTimeBuild));
      AdhocWorkspace adhocWorkspace = new();
      return RepositoryLoad.FromSolution(adhocWorkspace.CurrentSolution, Path.Combine(repositoryRoot, "fixture.slnx"), [.. files], new WorkspaceOwner(adhocWorkspace, this));
    }
  }
}
