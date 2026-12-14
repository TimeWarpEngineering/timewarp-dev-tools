#region Purpose
// Hides or shows the diagram list, so a wide diagram or the source pane gets the page's width.
#endregion

#region Design
// The choice is per circuit and holds across selections and live reloads.
#endregion

namespace TimeWarp.DevTools.Diagrams.Features.Diagrams;

partial class DiagramsState
{
  public static class ToggleListActionSet
  {
    public sealed class Action : IAction;

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private DiagramsState DiagramsState => Store.GetState<DiagramsState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        DiagramsState.ListHidden = !DiagramsState.ListHidden;
        return default;
      }
    }
  }
}
