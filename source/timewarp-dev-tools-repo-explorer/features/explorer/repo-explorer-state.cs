#region Purpose
// The Repo Explorer page's state: the loaded result, whether a load is running, and the open folder listing.
#endregion

#region Design
// Per circuit. Which repository the host maps is RepositoryExplorer's (a singleton), so every
// circuit and a browser reload see the same choice; this state holds what this page shows of it.
// FolderListing is null while the browse control is closed.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

public sealed partial class RepoExplorerState : State<RepoExplorerState>
{
  public RepositoryExplorerResult? RepositoryExplorerResult { get; private set; }

  public bool Loading { get; private set; }

  public FolderListing? FolderListing { get; private set; }

  public override void Initialize()
  {
    RepositoryExplorerResult = null;
    Loading = false;
    FolderListing = null;
  }
}
