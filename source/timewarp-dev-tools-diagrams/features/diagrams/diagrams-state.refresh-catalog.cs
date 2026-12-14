#region Purpose
// Shows the catalog a live reload produced.
#endregion

#region Design
// DiagramWorkspace raises CatalogChanged on its timer thread; the page marshals it onto the circuit and dispatches this. Only a newer catalog of the repository on screen is adopted, so a late event never replaces a newer load or another repository.
#endregion

namespace TimeWarp.DevTools.Diagrams.Features.Diagrams;

partial class DiagramsState
{
  public static class RefreshCatalogActionSet
  {
    public sealed class Action : IAction;

    public sealed class Handler(IStore store, DiagramWorkspace diagramWorkspace) : StateActionHandler<Action>(store)
    {
      private DiagramsState DiagramsState => Store.GetState<DiagramsState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        if (diagramWorkspace.LatestDiagramCatalogResult is DiagramCatalogResult { DiagramCatalog: DiagramCatalog diagramCatalog } diagramCatalogResult
          && DiagramsState.DiagramCatalogResult?.DiagramCatalog is DiagramCatalog shownDiagramCatalog
          && string.Equals(diagramCatalog.RepositoryRoot, shownDiagramCatalog.RepositoryRoot, StringComparison.Ordinal)
          && diagramCatalog.Version > shownDiagramCatalog.Version)
        {
          DiagramsState.Adopt(diagramCatalogResult);
        }

        return default;
      }
    }
  }
}
