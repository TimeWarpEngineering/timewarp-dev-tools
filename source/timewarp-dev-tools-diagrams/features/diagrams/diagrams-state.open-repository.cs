#region Purpose
// Draws the repository at a path the user typed or picked in the browse control.
#endregion

#region Design
// DiagramWorkspace keeps the choice in memory for the running host and moves its file watcher there. A path that does not exist or has no .slnx at its root comes back as a message, so the page keeps its chooser. Picking closes the browse control.
// A link names a diagram of the repository on screen, so another repository starts at the default
// selection: RouteSubPath and SelectedId are cleared before the new catalog is adopted, so Adopt picks
// the default diagram (reopening the same repository too, review round 1 M2), and the page then moves
// the address bar back to /diagrams, which a cold load of /diagrams also shows (task 028).
// The awaited result is read into a local before DiagramsState is read: the store state can be
// replaced by another action (a clone) during the await, and a receiver read before it would write
// into the replaced instance.
#endregion

namespace TimeWarp.DevTools.Diagrams.Features.Diagrams;

partial class DiagramsState
{
  public static class OpenRepositoryActionSet
  {
    public sealed class Action : IAction
    {
      public Action(string repositoryRoot)
      {
        RepositoryRoot = repositoryRoot ?? "";
      }

      public string RepositoryRoot { get; }
    }

    public sealed class Handler(IStore store, DiagramWorkspace diagramWorkspace) : StateActionHandler<Action>(store)
    {
      private DiagramsState DiagramsState => Store.GetState<DiagramsState>();

      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        DiagramCatalogResult diagramCatalogResult = await diagramWorkspace.LatestAsync(diagramWorkspace.OpenAsync(action.RepositoryRoot));
        DiagramsState.RouteSubPath = "";
        DiagramsState.SelectedId = null;
        DiagramsState.RouteMessage = null;
        DiagramsState.SelectedElement = null;
        DiagramsState.Adopt(diagramCatalogResult);
        DiagramsState.Loading = false;
        DiagramsState.FolderListing = null;
      }
    }
  }
}
