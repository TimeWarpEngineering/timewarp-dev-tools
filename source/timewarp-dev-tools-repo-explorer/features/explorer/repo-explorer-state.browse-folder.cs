#region Purpose
// Opens the browse control on a folder of the machine that runs the host, or walks into another one.
#endregion

#region Design
// FolderBrowser.StartFolder turns the given path into a folder that exists (the path, its nearest
// existing ancestor, or the home folder), so a half-typed path still opens somewhere useful.
// The listing reads the disk on the thread pool, off the circuit's renderer. A load can replace
// the state during the await, so resolve the receiver only after the listing is ready.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

partial class RepoExplorerState
{
  public static class BrowseFolderActionSet
  {
    public sealed class Action : IAction
    {
      public Action(string folderPath)
      {
        FolderPath = folderPath ?? "";
      }

      public string FolderPath { get; }
    }

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private RepoExplorerState RepoExplorerState => Store.GetState<RepoExplorerState>();

      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        string folderPath = action.FolderPath;
        FolderListing folderListing = await Task.Run(() => FolderBrowser.List(FolderBrowser.StartFolder(folderPath)), cancellationToken);
        RepoExplorerState.FolderListing = folderListing;
      }
    }
  }
}
