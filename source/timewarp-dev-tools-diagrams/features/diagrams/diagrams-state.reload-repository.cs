#region Purpose
// Loads the current repository again: the solution, every model file, and a new file watcher.
#endregion

#region Design
// Live reload follows new files, folder moves and project changes. After a failed load, a solution or
// project edit retries the load. Use Reload to restart a watcher that stopped or could not start.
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
