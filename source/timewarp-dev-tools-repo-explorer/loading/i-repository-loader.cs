#region Purpose
// The seam that turns a repository root folder into a Roslyn Solution for the map.
#endregion

#region Design
// The map builder reads only the Solution, so how the projects were found stays behind this one
// interface. Slice 1 implements it with SolutionRepositoryLoader (the root .slnx). A later slice
// adds project discovery for a repository with no solution as a second implementation.
// A loader reports an expected gap (no solution, nothing to load) as a RepositoryLoad message.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Loading;

public interface IRepositoryLoader
{
  Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken);
}
