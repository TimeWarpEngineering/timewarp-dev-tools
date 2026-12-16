#region Purpose
// The stages a repository load goes through, in order, for the page's progress line.
#endregion

#region Design
// OpeningSolution: finding the .slnx, starting the MSBuild workspace and its BuildHost, up to the
// first project the workspace has read. DesignTimeBuild: the rest of OpenSolutionAsync, which
// evaluates and design-time builds every project; Roslyn gives no count the page can trust, so it
// reports only start and completion. MappingProjects: RepositoryMapBuilder compiles and scans each
// project, counted n of N.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Loading;

public enum RepositoryLoadStage
{
  OpeningSolution,
  DesignTimeBuild,
  MappingProjects,
}
