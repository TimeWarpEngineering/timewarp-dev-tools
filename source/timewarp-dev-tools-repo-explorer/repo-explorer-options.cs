#region Purpose
// The one input the repo explorer reads: the root folder of the repository to map.
#endregion

#region Design
// The host names a repository, not a solution. AddRepoExplorer(path) sets RepositoryRoot; without
// it the plugin reads the configuration key RepoExplorer:RepositoryRoot. This is the first
// repository the page shows. The page can choose another one (a typed path, or the server-side
// browse control); RepositoryExplorer keeps that choice in memory and never writes it back here.
// RelatedLinksTimeoutMilliseconds (task 029) is how long a type or slice pane waits for each
// related-link contributor before it shows that contributor's "did not answer" note.
#endregion

namespace TimeWarp.DevTools.RepoExplorer;

public sealed class RepoExplorerOptions
{
  public const string SectionName = "RepoExplorer";

  public const string RepositoryRootKey = SectionName + ":RepositoryRoot";

  public const int DefaultRelatedLinksTimeoutMilliseconds = 5_000;

  public string? RepositoryRoot { get; set; }

  public int RelatedLinksTimeoutMilliseconds { get; set; } = DefaultRelatedLinksTimeoutMilliseconds;
}
