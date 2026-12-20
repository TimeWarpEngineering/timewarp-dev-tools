#region Purpose
// Selects the diagram the viewport and the source pane show.
#endregion

#region Design
// An id the catalog does not hold is ignored. A sidebar click dispatches this and then puts the
// diagram's link in the address bar (Navigate), so the diagram shows at once and the URL follows; a
// selected diagram names no element and has no not-found note (task 028).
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
          DiagramsState.SelectedElement = null;
          DiagramsState.RouteMessage = null;
        }

        return default;
      }
    }
  }
}
