#region Purpose
// The seam that turns a repository root folder into a Roslyn Solution for the map.
#endregion

#region Design
// The map builder reads only the Solution, so how the projects were found stays behind this one
// interface. Slice 1 implements it with SolutionRepositoryLoader (the root .slnx). A later slice
// adds project discovery for a repository with no solution as a second implementation.
// A loader reports an expected gap (no solution, nothing to load) as a RepositoryLoad message.
// Progress (task 024) is optional: a loader that reports no stages keeps only the two-argument
// LoadAsync, and the progress overload forwards to it. SolutionRepositoryLoader reports opening the
// solution and the design-time build; the map builder reports the projects after it.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Loading;

public interface IRepositoryLoader
{
  Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken);

  Task<RepositoryLoad> LoadAsync(string repositoryRoot, IProgress<RepositoryLoadProgress>? progress, CancellationToken cancellationToken) =>
    LoadAsync(repositoryRoot, cancellationToken);
}
