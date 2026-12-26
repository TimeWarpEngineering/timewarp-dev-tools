#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:project $(SourceDirectory)timewarp-dev-tools-repo-explorer/timewarp-dev-tools-repo-explorer.csproj
#:property PublishAot=false

#region Purpose
// RepositoryExplorer's recent repositories (task 022): the roots this host run mapped, most recent
// first, once each, at most eight; a failed load leaves the list alone, a replaced load that maps is
// listed behind the choice that replaced it, and a new explorer (a restart) starts with none.
#endregion

#region Design
// A mapping loader answers every root with a one-project in-memory solution, so each load brings a
// map without a design-time build; it can hold a root's first load open until the test releases it,
// so two Opens overlap and the earlier one finishes last, while a later load of the same root runs. Each repository is an empty temp folder, which is
// all RepositoryExplorer checks before it calls the loader; deleting one stands in for a repository
// that disappeared.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace RepositoryExplorerRecent_
{
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.Text;
  using Microsoft.Extensions.Logging.Abstractions;
  using Microsoft.Extensions.Options;
  using TimeWarp.DevTools.RepoExplorer;
  using TimeWarp.DevTools.RepoExplorer.Loading;

  [TestTag("RepoExplorer")]
  [Timeout(120_000)]
  public class Recent_Given_
  {
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(30);
    private static string TempRoot = "";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Recent_Given_>();

    public static async Task SetupOnce()
    {
      TempRoot = Path.Combine(Path.GetTempPath(), "repository-explorer-recent-" + Guid.NewGuid().ToString("N"));
      Directory.CreateDirectory(TempRoot);
      await Task.CompletedTask;
    }

    public static async Task CleanUpOnce()
    {
      try
      {
        Directory.Delete(TempRoot, recursive: true);
      }
      catch (IOException)
      {
      }

      await Task.CompletedTask;
    }

    public static async Task TwoRepositories_Should_ListMostRecentFirstOnceEach()
    {
      string first = Repository("order-first");
      string second = Repository("order-second");
      RepositoryExplorer repositoryExplorer = Create(first, new MappingRepositoryLoader());
      repositoryExplorer.RecentRepositories.ShouldBeEmpty();

      (await repositoryExplorer.GetAsync()).RepositoryMap.ShouldNotBeNull();
      repositoryExplorer.RecentRepositories.ShouldBe([first]);

      (await repositoryExplorer.OpenAsync(second)).RepositoryMap.ShouldNotBeNull();
      repositoryExplorer.RecentRepositories.ShouldBe([second, first]);

      await repositoryExplorer.OpenAsync(first + Path.DirectorySeparatorChar);
      repositoryExplorer.RecentRepositories.ShouldBe([first, second]);

      await repositoryExplorer.ReloadAsync();
      repositoryExplorer.RecentRepositories.ShouldBe([first, second]);

      await repositoryExplorer.GetAsync();
      repositoryExplorer.RecentRepositories.ShouldBe([first, second]);
    }

    public static async Task MoreThanTheLimit_Should_KeepTheLatestEight()
    {
      string[] roots = [.. Enumerable.Range(0, 10).Select(index => Repository($"cap-{index}"))];
      RepositoryExplorer repositoryExplorer = Create(null, new MappingRepositoryLoader());

      foreach (string root in roots)
      {
        (await repositoryExplorer.OpenAsync(root)).RepositoryMap.ShouldNotBeNull();
      }

      RepositoryExplorer.RecentRepositoryLimit.ShouldBe(8);
      repositoryExplorer.RecentRepositories.ShouldBe([.. roots.Reverse().Take(8)]);

      await repositoryExplorer.OpenAsync(roots[5]);
      repositoryExplorer.RecentRepositories.ShouldBe([roots[5], roots[9], roots[8], roots[7], roots[6], roots[4], roots[3], roots[2]]);
    }

    public static async Task RemovedRepository_Should_ShowTheMessageAndStayListed()
    {
      string kept = Repository("removed-kept");
      string removed = Repository("removed-gone");
      RepositoryExplorer repositoryExplorer = Create(kept, new MappingRepositoryLoader());
      await repositoryExplorer.GetAsync();
      await repositoryExplorer.OpenAsync(removed);
      await repositoryExplorer.OpenAsync(kept);
      repositoryExplorer.RecentRepositories.ShouldBe([kept, removed]);
      Directory.Delete(removed);

      RepositoryExplorerResult removedRepositoryExplorerResult = await repositoryExplorer.OpenAsync(removed);

      removedRepositoryExplorerResult.RepositoryMap.ShouldBeNull();
      removedRepositoryExplorerResult.Message.ShouldBe($"The repository path {removed} does not exist.");
      repositoryExplorer.RecentRepositories.ShouldBe([kept, removed]);

      (await repositoryExplorer.OpenAsync(kept)).RepositoryMap.ShouldNotBeNull();
      repositoryExplorer.RecentRepositories.ShouldBe([kept, removed]);
    }

    public static async Task LoaderMessage_Should_NotBeListed()
    {
      string mapped = Repository("message-mapped");
      string unmapped = Repository("message-unmapped");
      RepositoryExplorer repositoryExplorer = Create(mapped, new MappingRepositoryLoader(unmapped));
      await repositoryExplorer.GetAsync();

      RepositoryExplorerResult repositoryExplorerResult = await repositoryExplorer.OpenAsync(unmapped);

      repositoryExplorerResult.Message.ShouldBe(MappingRepositoryLoader.MessageFor(unmapped));
      repositoryExplorer.RecentRepositories.ShouldBe([mapped]);
    }

    public static async Task Restart_Should_ListOnlyTheConfiguredRepository()
    {
      string configured = Repository("restart-configured");
      string other = Repository("restart-other");
      RepositoryExplorer firstRunRepositoryExplorer = Create(configured, new MappingRepositoryLoader());
      await firstRunRepositoryExplorer.GetAsync();
      await firstRunRepositoryExplorer.OpenAsync(other);
      firstRunRepositoryExplorer.RecentRepositories.ShouldBe([other, configured]);

      RepositoryExplorer secondRunRepositoryExplorer = Create(configured, new MappingRepositoryLoader());
      secondRunRepositoryExplorer.RecentRepositories.ShouldBeEmpty();
      await secondRunRepositoryExplorer.GetAsync();

      secondRunRepositoryExplorer.RecentRepositories.ShouldBe([configured]);
    }

    public static async Task ReplacedLoad_Should_BeListedBehindTheLaterChoice()
    {
      string earlier = Repository("replaced-earlier");
      string later = Repository("replaced-later");
      MappingRepositoryLoader mappingRepositoryLoader = new();
      mappingRepositoryLoader.Hold(earlier);
      RepositoryExplorer repositoryExplorer = Create(null, mappingRepositoryLoader);

      Task<RepositoryExplorerResult> earlierLoad = repositoryExplorer.OpenAsync(earlier);
      Task<RepositoryExplorerResult> waiting = repositoryExplorer.LatestAsync(earlierLoad);
      (await repositoryExplorer.OpenAsync(later).WaitAsync(Wait)).RepositoryMap.ShouldNotBeNull();
      (await waiting.WaitAsync(Wait)).RepositoryRoot.ShouldBe(later);
      earlierLoad.IsCompleted.ShouldBeFalse();
      mappingRepositoryLoader.Release(earlier);
      (await earlierLoad.WaitAsync(Wait)).RepositoryMap.ShouldNotBeNull();

      repositoryExplorer.RecentRepositories.ShouldBe([later, earlier]);
      repositoryExplorer.RecentRepositories[0].ShouldBe(later);
    }

    public static async Task ReplacedLoad_Should_NotPromoteARootALaterLoadListed()
    {
      string held = Repository("promote-held");
      string other = Repository("promote-other");
      MappingRepositoryLoader mappingRepositoryLoader = new();
      mappingRepositoryLoader.Hold(held);
      RepositoryExplorer repositoryExplorer = Create(null, mappingRepositoryLoader);

      Task<RepositoryExplorerResult> heldLoad = repositoryExplorer.OpenAsync(held);
      (await repositoryExplorer.OpenAsync(other).WaitAsync(Wait)).RepositoryMap.ShouldNotBeNull();
      (await repositoryExplorer.OpenAsync(held).WaitAsync(Wait)).RepositoryMap.ShouldNotBeNull();
      repositoryExplorer.RecentRepositories.ShouldBe([held, other]);

      mappingRepositoryLoader.Release(held);
      (await heldLoad.WaitAsync(Wait)).RepositoryMap.ShouldNotBeNull();

      repositoryExplorer.RecentRepositories.ShouldBe([held, other]);
    }

    private static RepositoryExplorer Create(string? repositoryRoot, MappingRepositoryLoader mappingRepositoryLoader) =>
      new
      (
        Options.Create(new RepoExplorerOptions { RepositoryRoot = repositoryRoot }),
        mappingRepositoryLoader,
        NullLogger<RepositoryExplorer>.Instance
      );

    private static string Repository(string name)
    {
      string repositoryRoot = Path.Combine(TempRoot, name);
      Directory.CreateDirectory(repositoryRoot);
      return repositoryRoot;
    }
  }

  internal sealed class MappingRepositoryLoader(params string[] messageRoots) : IRepositoryLoader
  {
    private readonly Lock GatesLock = new();
    private readonly Dictionary<string, TaskCompletionSource> Gates = new(StringComparer.Ordinal);
    private readonly HashSet<string> TakenGates = new(StringComparer.Ordinal);

    public static string MessageFor(string repositoryRoot) => "No solution at " + repositoryRoot;

    public void Hold(string repositoryRoot)
    {
      lock (GatesLock)
      {
        Gates[repositoryRoot] = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
      }
    }

    public void Release(string repositoryRoot)
    {
      lock (GatesLock)
      {
        Gates[repositoryRoot].TrySetResult();
      }
    }

    public async Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken)
    {
      TaskCompletionSource? taskCompletionSource;
      lock (GatesLock)
      {
        if (!Gates.TryGetValue(repositoryRoot, out taskCompletionSource) || !TakenGates.Add(repositoryRoot))
        {
          taskCompletionSource = null;
        }
      }

      if (taskCompletionSource is not null)
      {
        await taskCompletionSource.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
      }

      if (messageRoots.Contains(repositoryRoot, StringComparer.Ordinal))
      {
        return RepositoryLoad.FromMessage(MessageFor(repositoryRoot));
      }

      string projectFolder = Path.Combine(repositoryRoot, "source", "app");
      AdhocWorkspace adhocWorkspace = new();
      ProjectInfo projectInfo = ProjectInfo.Create(ProjectId.CreateNewId(), VersionStamp.Default, "app", "app", LanguageNames.CSharp, filePath: Path.Combine(projectFolder, "app.csproj"))
        .WithDefaultNamespace("App");
      Project project = adhocWorkspace.AddProject(projectInfo);
      adhocWorkspace.AddDocument
      (
        DocumentInfo.Create
        (
          DocumentId.CreateNewId(project.Id),
          "orders.cs",
          filePath: Path.Combine(projectFolder, "orders.cs"),
          loader: TextLoader.From(TextAndVersion.Create(SourceText.From("namespace App.Features.Orders;\n\npublic class Order;\n"), VersionStamp.Default))
        )
      );
      return RepositoryLoad.FromSolution(adhocWorkspace.CurrentSolution, Path.Combine(repositoryRoot, "recent-repository.slnx"), [], adhocWorkspace);
    }
  }
}
