#region Purpose
// Loads the current repository again: the solution, every model file, and a new file watcher.
#endregion

#region Design
// Live reload covers edits to existing files; Reload is for a project added to the solution or a watcher that could not start.
// The awaited result is read into a local before DiagramsState is read: the store state can be
// replaced by another action (a clone) during the await, and a receiver read before it would write
// into the replaced instance.
#endregion

namespace TimeWarp.DevTools.Diagrams.Features.Diagrams;

partial class DiagramsState
{
  public static class ReloadRepositoryActionSet
  {
    public sealed class Action : IAction;

    public sealed class Handler(IStore store, DiagramWorkspace diagramWorkspace) : StateActionHandler<Action>(store)
    {
      private DiagramsState DiagramsState => Store.GetState<DiagramsState>();

      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        DiagramCatalogResult diagramCatalogResult = await diagramWorkspace.LatestAsync(diagramWorkspace.ReloadAsync());
        DiagramsState.Adopt(diagramCatalogResult);
        DiagramsState.Loading = false;
      }
    }
  }
}
