#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:project $(SourceDirectory)timewarp-dev-tools-repo-explorer/timewarp-dev-tools-repo-explorer.csproj
#:property PublishAot=false

#region Purpose
// RepositoryExplorer starts on the configured repository, opens another one on request, and keeps
// that choice in memory for Get and Reload.
#endregion

#region Design
// A recording loader stands in for MSBuildWorkspace: it answers every root with a message that names
// the root, so each test sees which repository was loaded without a design-time build. The folders
// are fixture folders and a temp path that does not exist. A gated loader holds a load open until the
// test releases it, so two Opens overlap and the earlier one finishes last.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace RepositoryExplorer_
{
  using Microsoft.Extensions.Logging.Abstractions;
  using Microsoft.Extensions.Options;
  using TimeWarp.DevTools.RepoExplorer;
  using TimeWarp.DevTools.RepoExplorer.Loading;

  [TestTag("RepoExplorer")]
  public class Open_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<Open_Given_>();

    public static async Task ConfiguredRoot_Should_BeTheFirstRepository()
    {
      string sampleRepository = Fixture("sample-repository");
      RepositoryExplorer repositoryExplorer = Create(sampleRepository, out RecordingRepositoryLoader recordingRepositoryLoader);

      RepositoryExplorerResult repositoryExplorerResult = await repositoryExplorer.GetAsync();

      repositoryExplorerResult.RepositoryRoot.ShouldBe(sampleRepository);
      repositoryExplorer.RepositoryRoot.ShouldBe(sampleRepository);
      recordingRepositoryLoader.Roots.ShouldBe([sampleRepository]);
    }

    public static async Task OpenedRoot_Should_HoldForGetAndReload()
    {
      string sampleRepository = Fixture("sample-repository");
      string withoutSolution = Fixture("browse", "without-solution");
      RepositoryExplorer repositoryExplorer = Create(sampleRepository, out RecordingRepositoryLoader recordingRepositoryLoader);
      await repositoryExplorer.GetAsync();

      RepositoryExplorerResult openedRepositoryExplorerResult = await repositoryExplorer.OpenAsync(withoutSolution + Path.DirectorySeparatorChar);
      RepositoryExplorerResult gotRepositoryExplorerResult = await repositoryExplorer.GetAsync();
      RepositoryExplorerResult reloadedRepositoryExplorerResult = await repositoryExplorer.ReloadAsync();

      openedRepositoryExplorerResult.RepositoryRoot.ShouldBe(withoutSolution);
      openedRepositoryExplorerResult.Message.ShouldBe(RecordingRepositoryLoader.MessageFor(withoutSolution));
      gotRepositoryExplorerResult.ShouldBeSameAs(openedRepositoryExplorerResult);
      reloadedRepositoryExplorerResult.RepositoryRoot.ShouldBe(withoutSolution);
      recordingRepositoryLoader.Roots.ShouldBe([sampleRepository, withoutSolution, withoutSolution]);
    }

    public static async Task MissingPath_Should_BeAMessageAndStayChosen()
    {
      string missing = Path.Combine(Path.GetTempPath(), "repository-explorer-missing-" + Guid.NewGuid().ToString("N"));
      RepositoryExplorer repositoryExplorer = Create(Fixture("sample-repository"), out RecordingRepositoryLoader recordingRepositoryLoader);

      RepositoryExplorerResult repositoryExplorerResult = await repositoryExplorer.OpenAsync(missing);

      repositoryExplorerResult.RepositoryMap.ShouldBeNull();
      repositoryExplorerResult.Message.ShouldBe($"The repository path {missing} does not exist.");
      (await repositoryExplorer.ReloadAsync()).Message.ShouldBe($"The repository path {missing} does not exist.");
      recordingRepositoryLoader.Roots.ShouldBeEmpty();
    }

    public static async Task NoConfiguredRoot_Should_AskForAPath()
    {
      RepositoryExplorer repositoryExplorer = Create(null, out RecordingRepositoryLoader recordingRepositoryLoader);

      RepositoryExplorerResult repositoryExplorerResult = await repositoryExplorer.GetAsync();

      repositoryExplorerResult.RepositoryRoot.ShouldBeNull();
      repositoryExplorerResult.Message.ShouldNotBeNull();
      repositoryExplorerResult.Message.ShouldStartWith("No repository is configured. Type a repository path or browse");
      recordingRepositoryLoader.Roots.ShouldBeEmpty();
    }

    public static async Task HomeRelativePath_Should_ResolveAgainstTheHomeFolder()
    {
      string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
      RepositoryExplorer repositoryExplorer = Create(null, out RecordingRepositoryLoader recordingRepositoryLoader);

      RepositoryExplorerResult repositoryExplorerResult = await repositoryExplorer.OpenAsync("~");

      repositoryExplorerResult.RepositoryRoot.ShouldBe(Path.TrimEndingDirectorySeparator(home));
      recordingRepositoryLoader.Roots.ShouldBe([Path.TrimEndingDirectorySeparator(home)]);
      RepositoryExplorer.ExpandHome("~/code").ShouldBe(Path.Combine(home, "code"));
      RepositoryExplorer.ExpandHome("/srv/code").ShouldBe("/srv/code");
    }

    public static async Task OverlappingOpens_Should_SettleOnTheLaterChoice()
    {
      string sampleRepository = Fixture("sample-repository");
      string withoutSolution = Fixture("browse", "without-solution");
      GatedRepositoryLoader gatedRepositoryLoader = new();
      RepositoryExplorer repositoryExplorer = new
      (
        Options.Create(new RepoExplorerOptions { RepositoryRoot = null }),
        gatedRepositoryLoader,
        NullLogger<RepositoryExplorer>.Instance
      );

      Task<RepositoryExplorerResult> earlierLoad = repositoryExplorer.OpenAsync(sampleRepository);
      Task<RepositoryExplorerResult> earlier = repositoryExplorer.LatestAsync(earlierLoad);
      Task<RepositoryExplorerResult> later = repositoryExplorer.LatestAsync(repositoryExplorer.OpenAsync(withoutSolution));
      gatedRepositoryLoader.Release(withoutSolution);
      try
      {
        RepositoryExplorerResult laterRepositoryExplorerResult = await later.WaitAsync(TimeSpan.FromSeconds(10));
        RepositoryExplorerResult earlierRepositoryExplorerResult = await earlier.WaitAsync(TimeSpan.FromSeconds(10));

        laterRepositoryExplorerResult.RepositoryRoot.ShouldBe(withoutSolution);
        earlierRepositoryExplorerResult.ShouldBeSameAs(laterRepositoryExplorerResult);
        earlierLoad.IsCompleted.ShouldBeFalse();
      }
      finally
      {
        gatedRepositoryLoader.Release(sampleRepository);
      }

      await earlierLoad.WaitAsync(TimeSpan.FromSeconds(10));
      (await repositoryExplorer.GetAsync()).RepositoryRoot.ShouldBe(withoutSolution);
      repositoryExplorer.RepositoryRoot.ShouldBe(withoutSolution);
    }

    private static RepositoryExplorer Create(string? repositoryRoot, out RecordingRepositoryLoader recordingRepositoryLoader)
    {
      recordingRepositoryLoader = new RecordingRepositoryLoader();
      return new RepositoryExplorer
      (
        Options.Create(new RepoExplorerOptions { RepositoryRoot = repositoryRoot }),
        recordingRepositoryLoader,
        NullLogger<RepositoryExplorer>.Instance
      );
    }

    private static string Fixture(params string[] parts) =>
      Path.Combine([FixturesRoot(), .. parts]);

    private static string FixturesRoot([CallerFilePath] string callerPath = "")
    {
      DirectoryInfo? directoryInfo = new FileInfo(callerPath).Directory;
      while (directoryInfo is not null && !File.Exists(Path.Combine(directoryInfo.FullName, "timewarp-dev-tools.slnx")))
      {
        directoryInfo = directoryInfo.Parent;
      }

      string root = directoryInfo?.FullName ?? throw new InvalidOperationException($"No timewarp-dev-tools.slnx above {callerPath}.");
      return Path.Combine(root, "tests", "fixtures", "repo-explorer");
    }
  }

  internal sealed class RecordingRepositoryLoader : IRepositoryLoader
  {
    private readonly Lock RootsLock = new();
    private readonly List<string> RootList = [];

    public string[] Roots
    {
      get
      {
        lock (RootsLock)
        {
          return [.. RootList];
        }
      }
    }

    public static string MessageFor(string repositoryRoot) => "Recorded " + repositoryRoot;

    public Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken)
    {
      lock (RootsLock)
      {
        RootList.Add(repositoryRoot);
      }

      return Task.FromResult(RepositoryLoad.FromMessage(MessageFor(repositoryRoot)));
    }
  }

  internal sealed class GatedRepositoryLoader : IRepositoryLoader
  {
    private readonly Lock GatesLock = new();
    private readonly Dictionary<string, TaskCompletionSource> Gates = new(StringComparer.Ordinal);

    public void Release(string repositoryRoot) => Gate(repositoryRoot).TrySetResult();

    public async Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken)
    {
      await Gate(repositoryRoot).Task.WaitAsync(cancellationToken).ConfigureAwait(false);
      return RepositoryLoad.FromMessage(RecordingRepositoryLoader.MessageFor(repositoryRoot));
    }

    private TaskCompletionSource Gate(string repositoryRoot)
    {
      lock (GatesLock)
      {
        if (!Gates.TryGetValue(repositoryRoot, out TaskCompletionSource? taskCompletionSource))
        {
          taskCompletionSource = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
          Gates[repositoryRoot] = taskCompletionSource;
        }

        return taskCompletionSource;
      }
    }
  }
}
