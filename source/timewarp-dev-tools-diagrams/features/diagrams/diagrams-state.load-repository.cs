#region Purpose
// Shows the repository the host draws now: the configured one, or the one chosen earlier.
#endregion

#region Design
// The page dispatches this when it initializes. DiagramWorkspace shares one load per repository, so the prerender and the circuit read the same catalog, and LatestAsync returns the live-reloaded snapshot.
// The awaited result is read into a local before DiagramsState is read: the store state can be
// replaced by another action (a clone) during the await, and a receiver read before it would write
// into the replaced instance.
#endregion

namespace TimeWarp.DevTools.Diagrams.Features.Diagrams;

partial class DiagramsState
{
  public static class LoadRepositoryActionSet
  {
    public sealed class Action : IAction;

    public sealed class Handler(IStore store, DiagramWorkspace diagramWorkspace) : StateActionHandler<Action>(store)
    {
      private DiagramsState DiagramsState => Store.GetState<DiagramsState>();

      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        DiagramCatalogResult diagramCatalogResult = await diagramWorkspace.LatestAsync(diagramWorkspace.GetAsync());
        DiagramsState.Adopt(diagramCatalogResult);
        DiagramsState.Loading = false;
      }
    }
  }
}
