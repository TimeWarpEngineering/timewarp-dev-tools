#region Purpose
// Opens the browse control on a folder of the machine that runs the host, or walks into another one.
#endregion

#region Design
// The Repo Explorer's FolderBrowser lists the folders and marks the ones with a .slnx; StartFolder turns a half-typed path into a folder that exists. The listing reads the disk on the thread pool.
// The awaited result is read into a local before DiagramsState is read: the store state can be
// replaced by another action (a clone) during the await, and a receiver read before it would write
// into the replaced instance.
#endregion

namespace TimeWarp.DevTools.Diagrams.Features.Diagrams;

partial class DiagramsState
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
      private DiagramsState DiagramsState => Store.GetState<DiagramsState>();

      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        string folderPath = action.FolderPath;
        FolderListing folderListing = await Task.Run(() => FolderBrowser.List(FolderBrowser.StartFolder(folderPath)), cancellationToken);
        DiagramsState.FolderListing = folderListing;
      }
    }
  }
}
