#region Purpose
// The one input the repo explorer reads: the root folder of the repository to map.
#endregion

#region Design
// The host names a repository, not a solution. AddRepoExplorer(path) sets RepositoryRoot; without
// it the plugin reads the configuration key RepoExplorer:RepositoryRoot. The plugin never browses
// the file system for a repository.
#endregion

namespace TimeWarp.DevTools.RepoExplorer;

public sealed class RepoExplorerOptions
{
  public const string SectionName = "RepoExplorer";

  public const string RepositoryRootKey = SectionName + ":RepositoryRoot";

  public string? RepositoryRoot { get; set; }
}
