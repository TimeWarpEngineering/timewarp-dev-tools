#region Purpose
// What the page shows of a running load: the repository, the stage the load reached, and how long it
// has run.
#endregion

#region Design
// RepositoryExplorer.RepositoryLoadStatus makes one from the current load each time it is read, so Elapsed is
// the time at that read. RepositoryRoot is the path as it was asked for (a leading ~ unexpanded).
#endregion

namespace TimeWarp.DevTools.RepoExplorer;

public sealed record RepositoryLoadStatus(string? RepositoryRoot, RepositoryLoadProgress RepositoryLoadProgress, TimeSpan Elapsed);
