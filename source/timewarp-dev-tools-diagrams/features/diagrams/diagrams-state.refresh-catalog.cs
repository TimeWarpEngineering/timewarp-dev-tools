#region Purpose
// Bring an idle circuit up to date after another tab loads a repository.
#endregion

#region Design
// Read the current snapshot on the circuit so queued events cannot restore a replaced load.
// A local load adopts its own result. An idle tab keeps its last good view on failure.
#endregion

namespace TimeWarp.DevTools.Diagrams.Features.Diagrams;

partial class DiagramsState
{
  public static class RefreshCatalogActionSet
  {
    public sealed class Action : IAction;

    public sealed class Handler(IStore store, DiagramWorkspace diagramWorkspace) : StateActionHandler<Action>(store)
    {
      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        DiagramsState diagramsState = Store.GetState<DiagramsState>();
        if (diagramsState.Loading || diagramsState.DiagramCatalogResult is not DiagramCatalogResult shownDiagramCatalogResult
          || diagramWorkspace.LatestDiagramCatalogResult is not DiagramCatalogResult diagramCatalogResult)
        {
          return default;
        }

        bool liveEdit = diagramCatalogResult.Generation == shownDiagramCatalogResult.Generation && diagramCatalogResult.DiagramCatalog?.Version > shownDiagramCatalogResult.DiagramCatalog?.Version;
        if (diagramCatalogResult.Generation > shownDiagramCatalogResult.Generation || liveEdit)
        {
          if (diagramCatalogResult.DiagramCatalog is null && shownDiagramCatalogResult.DiagramCatalog is not null)
          {
            diagramsState.FailedRepositoryRoot = diagramCatalogResult.RepositoryRoot;
          }
          else
          {
            diagramsState.Adopt(diagramCatalogResult);
          }
        }

        return default;
      }
    }
  }
}
