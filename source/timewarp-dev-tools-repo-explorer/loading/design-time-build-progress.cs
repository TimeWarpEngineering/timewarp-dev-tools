#region Purpose
// Turns the MSBuild workspace's first project report into the switch from opening the solution to
// the design-time build, and reports the design-time build's completion.
#endregion

#region Design
// Roslyn may report from several threads, so the switch happens once (Interlocked). Complete also
// makes the switch, so a solution whose workspace reported nothing still reports both stages.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Loading;

internal sealed class DesignTimeBuildProgress(IProgress<RepositoryLoadProgress>? progress) : IProgress<ProjectLoadProgress>
{
  private int Started;

  public void Report(ProjectLoadProgress value) => Start();

  public void Complete()
  {
    Start();
    progress?.Report(RepositoryLoadProgress.Finished(RepositoryLoadStage.DesignTimeBuild));
  }

  private void Start()
  {
    if (Interlocked.Exchange(ref Started, 1) == 0)
    {
      progress?.Report(RepositoryLoadProgress.Finished(RepositoryLoadStage.OpeningSolution));
      progress?.Report(RepositoryLoadProgress.Started(RepositoryLoadStage.DesignTimeBuild));
    }
  }
}
