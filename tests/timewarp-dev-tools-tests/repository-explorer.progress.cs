#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:package TimeWarp.Amuru
#:project $(SourceDirectory)timewarp-dev-tools-repo-explorer/timewarp-dev-tools-repo-explorer.csproj
#:property PublishAot=false

#region Purpose
// A repository load reports its stages in order (task 024): opening the solution, the design-time
// build, and mapping project n of N; RepositoryExplorer publishes the current load's stage and drops
// the reports of a load a later choice replaced.
#endregion

#region Design
// The stage sequence runs the real SolutionRepositoryLoader and RepositoryMapBuilder on the sample
// fixture (two projects), restored once in SetupOnce like repo-explorer-plugin.render.cs, with a
// progress that records every report on the reporting thread. The explorer test reads
// RepositoryLoadStatus inside LoadStatusChanged, read and kept under one lock so the list is in read
// order; events can coalesce (a read sees the latest report), so it checks the order of what it saw
// and that mapping counted 0, 1 and 2 of 2, not that it saw every report. The superseded case uses a scripted loader: the test pushes each report into a running load
// and decides when it finishes, so the earlier load reports after the later one started.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace RepositoryExplorerProgress_
{
  using Microsoft.Extensions.Logging.Abstractions;
  using Microsoft.Extensions.Options;
  using TimeWarp.Amuru;
  using TimeWarp.DevTools.RepoExplorer;
  using TimeWarp.DevTools.RepoExplorer.Loading;
  using TimeWarp.DevTools.RepoExplorer.Map;

  [TestTag("RepoExplorer")]
  [Timeout(300_000)]
  public class Progress_Given_
  {
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(30);

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Progress_Given_>();

    public static async Task SetupOnce()
    {
      CommandOutput commandOutput = await DotNet.Restore()
        .WithProject(Path.Combine(Fixture("sample-repository"), "sample-repository.slnx"))
        .WithNoValidation()
        .CaptureAsync();
      commandOutput.Success.ShouldBeTrue(commandOutput.Combined);
    }

    public static async Task FixtureLoad_Should_ReportEachStageInOrder()
    {
      string sampleRepository = Fixture("sample-repository");
      RecordingProgress recordingProgress = new();

      using RepositoryLoad repositoryLoad = await new SolutionRepositoryLoader().LoadAsync(sampleRepository, recordingProgress, CancellationToken.None);
      RepositoryMap repositoryMap = await RepositoryMapBuilder.BuildAsync(sampleRepository, repositoryLoad, recordingProgress, CancellationToken.None);

      repositoryMap.Projects.Length.ShouldBe(2);
      recordingProgress.Reports.ShouldBe
      ([
        new RepositoryLoadProgress(RepositoryLoadStage.OpeningSolution, 0, 1),
        new RepositoryLoadProgress(RepositoryLoadStage.OpeningSolution, 1, 1),
        new RepositoryLoadProgress(RepositoryLoadStage.DesignTimeBuild, 0, 1),
        new RepositoryLoadProgress(RepositoryLoadStage.DesignTimeBuild, 1, 1),
        new RepositoryLoadProgress(RepositoryLoadStage.MappingProjects, 0, 2),
        new RepositoryLoadProgress(RepositoryLoadStage.MappingProjects, 1, 2),
        new RepositoryLoadProgress(RepositoryLoadStage.MappingProjects, 2, 2),
      ]);
    }

    public static async Task FixtureExplorer_Should_PublishTheStagesAndClearWhenDone()
    {
      string sampleRepository = Fixture("sample-repository");
      RepositoryExplorer repositoryExplorer = Create(sampleRepository, new SolutionRepositoryLoader());
      Lock seenLock = new();
      List<RepositoryLoadStatus> seen = [];
      repositoryExplorer.LoadStatusChanged += () =>
      {
        lock (seenLock)
        {
          if (repositoryExplorer.RepositoryLoadStatus is RepositoryLoadStatus repositoryLoadStatus)
          {
            seen.Add(repositoryLoadStatus);
          }
        }
      };

      RepositoryExplorerResult repositoryExplorerResult = await repositoryExplorer.GetAsync().WaitAsync(TimeSpan.FromMinutes(2));

      repositoryExplorerResult.RepositoryMap.ShouldNotBeNull();
      repositoryExplorer.RepositoryLoadStatus.ShouldBeNull();
      RepositoryLoadStatus[] seenStatuses;
      lock (seenLock)
      {
        seenStatuses = [.. seen];
      }

      seenStatuses.ShouldNotBeEmpty();
      seenStatuses.ShouldAllBe(repositoryLoadStatus => repositoryLoadStatus.RepositoryRoot == sampleRepository);
      RepositoryLoadProgress[] distinct = [.. seenStatuses.Select(repositoryLoadStatus => repositoryLoadStatus.RepositoryLoadProgress).Distinct()];
      distinct.Select(Rank).ShouldBeInOrder(SortDirection.Ascending);
      distinct.Where(repositoryLoadProgress => repositoryLoadProgress.RepositoryLoadStage == RepositoryLoadStage.MappingProjects).ShouldBe
      ([
        new RepositoryLoadProgress(RepositoryLoadStage.MappingProjects, 0, 2),
        new RepositoryLoadProgress(RepositoryLoadStage.MappingProjects, 1, 2),
        new RepositoryLoadProgress(RepositoryLoadStage.MappingProjects, 2, 2),
      ]);
      seenStatuses.Select(repositoryLoadStatus => repositoryLoadStatus.Elapsed).ShouldBeInOrder(SortDirection.Ascending);
    }

    public static async Task SupersededLoad_Should_DropItsLateReports()
    {
      string earlierRoot = Fixture("sample-repository");
      string laterRoot = Fixture("browse", "without-solution");
      ScriptedRepositoryLoader scriptedRepositoryLoader = new();
      RepositoryExplorer repositoryExplorer = Create(null, scriptedRepositoryLoader);

      Task<RepositoryExplorerResult> earlier = repositoryExplorer.OpenAsync(earlierRoot);
      IProgress<RepositoryLoadProgress> earlierProgress = await scriptedRepositoryLoader.StartedAsync(earlierRoot).WaitAsync(Wait);
      earlierProgress.Report(RepositoryLoadProgress.Started(RepositoryLoadStage.DesignTimeBuild));
      repositoryExplorer.RepositoryLoadStatus.ShouldNotBeNull().RepositoryRoot.ShouldBe(earlierRoot);
      repositoryExplorer.RepositoryLoadStatus!.RepositoryLoadProgress.ShouldBe(RepositoryLoadProgress.Started(RepositoryLoadStage.DesignTimeBuild));

      Task<RepositoryExplorerResult> later = repositoryExplorer.OpenAsync(laterRoot);
      RepositoryLoadStatus laterRepositoryLoadStatus = repositoryExplorer.RepositoryLoadStatus.ShouldNotBeNull();
      laterRepositoryLoadStatus.RepositoryRoot.ShouldBe(laterRoot);
      laterRepositoryLoadStatus.RepositoryLoadProgress.ShouldBe(RepositoryLoadProgress.Started(RepositoryLoadStage.OpeningSolution));

      earlierProgress.Report(RepositoryLoadProgress.Finished(RepositoryLoadStage.DesignTimeBuild));
      earlierProgress.Report(new RepositoryLoadProgress(RepositoryLoadStage.MappingProjects, 3, 3));
      scriptedRepositoryLoader.Finish(earlierRoot);
      (await earlier.WaitAsync(Wait)).RepositoryRoot.ShouldBe(earlierRoot);

      RepositoryLoadStatus afterEarlierRepositoryLoadStatus = repositoryExplorer.RepositoryLoadStatus.ShouldNotBeNull();
      afterEarlierRepositoryLoadStatus.RepositoryRoot.ShouldBe(laterRoot);
      afterEarlierRepositoryLoadStatus.RepositoryLoadProgress.ShouldBe(RepositoryLoadProgress.Started(RepositoryLoadStage.OpeningSolution));

      IProgress<RepositoryLoadProgress> laterProgress = await scriptedRepositoryLoader.StartedAsync(laterRoot).WaitAsync(Wait);
      laterProgress.Report(RepositoryLoadProgress.Started(RepositoryLoadStage.DesignTimeBuild));
      repositoryExplorer.RepositoryLoadStatus.ShouldNotBeNull().RepositoryLoadProgress.ShouldBe(RepositoryLoadProgress.Started(RepositoryLoadStage.DesignTimeBuild));

      scriptedRepositoryLoader.Finish(laterRoot);
      (await repositoryExplorer.LatestAsync(earlier).WaitAsync(Wait)).RepositoryRoot.ShouldBe(laterRoot);
      (await later.WaitAsync(Wait)).RepositoryRoot.ShouldBe(laterRoot);
      repositoryExplorer.RepositoryLoadStatus.ShouldBeNull();
    }

    private static int Rank(RepositoryLoadProgress repositoryLoadProgress) =>
      ((int)repositoryLoadProgress.RepositoryLoadStage * 10_000) + repositoryLoadProgress.Done;

    private static RepositoryExplorer Create(string? repositoryRoot, IRepositoryLoader repositoryLoader) =>
      new
      (
        Options.Create(new RepoExplorerOptions { RepositoryRoot = repositoryRoot }),
        repositoryLoader,
        NullLogger<RepositoryExplorer>.Instance
      );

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

  file sealed class RecordingProgress : IProgress<RepositoryLoadProgress>
  {
    private readonly Lock ReportsLock = new();
    private readonly List<RepositoryLoadProgress> ReportList = [];

    public RepositoryLoadProgress[] Reports
    {
      get
      {
        lock (ReportsLock)
        {
          return [.. ReportList];
        }
      }
    }

    public void Report(RepositoryLoadProgress value)
    {
      lock (ReportsLock)
      {
        ReportList.Add(value);
      }
    }
  }

  file sealed class ScriptedRepositoryLoader : IRepositoryLoader
  {
    private readonly Lock RunsLock = new();
    private readonly Dictionary<string, (TaskCompletionSource<IProgress<RepositoryLoadProgress>> Started, TaskCompletionSource Finished)> Runs = new(StringComparer.Ordinal);

    public Task<IProgress<RepositoryLoadProgress>> StartedAsync(string repositoryRoot) => Run(repositoryRoot).Started.Task;

    public void Finish(string repositoryRoot) => Run(repositoryRoot).Finished.TrySetResult();

    public Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken) =>
      LoadAsync(repositoryRoot, null, cancellationToken);

    public async Task<RepositoryLoad> LoadAsync(string repositoryRoot, IProgress<RepositoryLoadProgress>? progress, CancellationToken cancellationToken)
    {
      (TaskCompletionSource<IProgress<RepositoryLoadProgress>> startedTaskCompletionSource, TaskCompletionSource finishedTaskCompletionSource) = Run(repositoryRoot);
      startedTaskCompletionSource.TrySetResult(progress ?? throw new InvalidOperationException("RepositoryExplorer passes a progress."));
      await finishedTaskCompletionSource.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
      return RepositoryLoad.FromMessage("Scripted " + repositoryRoot);
    }

    private (TaskCompletionSource<IProgress<RepositoryLoadProgress>> Started, TaskCompletionSource Finished) Run(string repositoryRoot)
    {
      lock (RunsLock)
      {
        if (!Runs.TryGetValue(repositoryRoot, out (TaskCompletionSource<IProgress<RepositoryLoadProgress>> Started, TaskCompletionSource Finished) run))
        {
          run = (new(TaskCreationOptions.RunContinuationsAsynchronously), new(TaskCreationOptions.RunContinuationsAsynchronously));
          Runs[repositoryRoot] = run;
        }

        return run;
      }
    }
  }
}
