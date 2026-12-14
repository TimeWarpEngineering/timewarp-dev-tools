#region Purpose
// Marks a load as running so the page shows the loading line before a long workspace load.
#endregion

#region Design
// The page dispatches this first and the load second; each dispatch re-renders the page.
#endregion

namespace TimeWarp.DevTools.Diagrams.Features.Diagrams;

partial class DiagramsState
{
  public static class StartLoadingActionSet
  {
    public sealed class Action : IAction;

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private DiagramsState DiagramsState => Store.GetState<DiagramsState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        DiagramsState.Loading = true;
        return default;
      }
    }
  }
}
