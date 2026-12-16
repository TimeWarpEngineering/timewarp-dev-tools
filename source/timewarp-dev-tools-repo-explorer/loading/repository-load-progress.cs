#region Purpose
// One progress report of a repository load: the stage and how far into it the load is.
#endregion

#region Design
// Every stage reports its start (Done 0) and its completion (Done == Total). A stage with no count
// (opening the solution, the design-time build) has Total 1, so it reports start and completion
// only. MappingProjects has Total = the project count and reports after each project it mapped.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Loading;

public sealed record RepositoryLoadProgress(RepositoryLoadStage RepositoryLoadStage, int Done, int Total)
{
  public bool Completed => Done >= Total;

  public static RepositoryLoadProgress Started(RepositoryLoadStage repositoryLoadStage) => new(repositoryLoadStage, 0, 1);

  public static RepositoryLoadProgress Finished(RepositoryLoadStage repositoryLoadStage) => new(repositoryLoadStage, 1, 1);
}
