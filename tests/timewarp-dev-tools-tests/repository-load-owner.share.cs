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

    public static async Task CatalogThenMap_Should_ShareOneLoadUntilOpenOrReload()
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

      (await diagramWorkspace.GetAsync()).DiagramCatalog.ShouldNotBeNull();
      fileRepositoryLoader.Disposals.ShouldBe(0);
      (await repositoryExplorer.GetAsync()).RepositoryMap.ShouldNotBeNull();
      fileRepositoryLoader.Loads.ShouldBe(1);
      fileRepositoryLoader.Disposals.ShouldBe(1);

      (await repositoryExplorer.ReloadAsync()).RepositoryMap.ShouldNotBeNull();
      fileRepositoryLoader.Loads.ShouldBe(2);
      (await diagramWorkspace.OpenAsync(other)).DiagramCatalog.ShouldNotBeNull();
      fileRepositoryLoader.Loads.ShouldBe(3);
      fileRepositoryLoader.Disposals.ShouldBe(2);
      repositoryExplorer.RepositoryRoot.ShouldBe(root);
      (await diagramWorkspace.ReloadAsync()).DiagramCatalog.ShouldNotBeNull();
      fileRepositoryLoader.Loads.ShouldBe(4);
      fileRepositoryLoader.Disposals.ShouldBe(3);
      await repositoryExplorer.OpenAsync(null);
      fileRepositoryLoader.Disposals.ShouldBe(4);
      diagramWorkspace.RepositoryRoot.ShouldBe(other);
    }

    public static async Task Replacement_Should_KeepActiveReadersAliveAndDropTheOldSolution()
    {
      FileRepositoryLoader fileRepositoryLoader = new();
      using RepositoryLoadOwner repositoryLoadOwner = new(fileRepositoryLoader);
      string root = AppContext.BaseDirectory;
      IRepositoryLoader firstRepositoryLoader = repositoryLoadOwner.Begin(replace: false);
      using RepositoryLoad catalogRepositoryLoad = await firstRepositoryLoader.LoadAsync(root, CancellationToken.None);
      using RepositoryLoad mapRepositoryLoad = await firstRepositoryLoader.LoadAsync(root, CancellationToken.None);
      mapRepositoryLoad.Solution.ShouldBeSameAs(catalogRepositoryLoad.Solution);

      IRepositoryLoader secondRepositoryLoader = repositoryLoadOwner.Begin(replace: true);
      using RepositoryLoad replacementRepositoryLoad = await secondRepositoryLoader.LoadAsync(root, CancellationToken.None);
      replacementRepositoryLoad.Solution.ShouldNotBeSameAs(mapRepositoryLoad.Solution);
      catalogRepositoryLoad.Dispose();
      fileRepositoryLoader.Disposals.ShouldBe(0);
      mapRepositoryLoad.Dispose();
      fileRepositoryLoader.Disposals.ShouldBe(1);
      replacementRepositoryLoad.Dispose();
      repositoryLoadOwner.Dispose();
      fileRepositoryLoader.Disposals.ShouldBe(2);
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

  file sealed class FileRepositoryLoader(Task? gateTask = null) : IRepositoryLoader
  {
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

    public async Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken)
    {
      Interlocked.Increment(ref LoadCount);
      await (gateTask ?? Task.CompletedTask);
      AdhocWorkspace adhocWorkspace = new();
      return RepositoryLoad.FromSolution(adhocWorkspace.CurrentSolution, Path.Combine(repositoryRoot, "fixture.slnx"), [], new WorkspaceOwner(adhocWorkspace, this));
    }
  }
}
