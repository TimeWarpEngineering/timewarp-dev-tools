#region Purpose
// The one input the diagrams plugin reads: the root folder of the repository to draw.
#endregion

#region Design
// AddDiagrams(path) sets RepositoryRoot. Without it the plugin reads Diagrams:RepositoryRoot, and
// then RepoExplorer:RepositoryRoot, so `dev run [path]` (which sets the Repo Explorer key) opens the
// same repository in both plugins. The page can choose another one; DiagramWorkspace keeps that
// choice in memory and never writes it back here.
// DebounceMilliseconds is how long the watcher waits after the last file event before it re-reads.
#endregion

namespace TimeWarp.DevTools.Diagrams;

public sealed class DiagramsOptions
{
  public const string SectionName = "Diagrams";

  public const string RepositoryRootKey = SectionName + ":RepositoryRoot";

  public const string RepoExplorerRepositoryRootKey = "RepoExplorer:RepositoryRoot";

  public const int DefaultDebounceMilliseconds = 300;

  public string? RepositoryRoot { get; set; }

  public int DebounceMilliseconds { get; set; } = DefaultDebounceMilliseconds;
}
