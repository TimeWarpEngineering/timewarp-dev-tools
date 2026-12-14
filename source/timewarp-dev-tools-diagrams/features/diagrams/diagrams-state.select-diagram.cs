#region Purpose
// Selects the diagram the viewport and the source pane show.
#endregion

#region Design
// An id the catalog does not hold is ignored.
#endregion

namespace TimeWarp.DevTools.Diagrams.Features.Diagrams;

partial class DiagramsState
{
  public static class SelectDiagramActionSet
  {
    public sealed class Action : IAction
    {
      public Action(string diagramId)
      {
        DiagramId = diagramId ?? "";
      }

      public string DiagramId { get; }
    }

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private DiagramsState DiagramsState => Store.GetState<DiagramsState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        if (DiagramsState.DiagramCatalogResult?.DiagramCatalog?.Find(action.DiagramId) is not null)
        {
          DiagramsState.SelectedId = action.DiagramId;
        }

        return default;
      }
    }
  }
}
