#region Purpose
// Shows or hides the read-only C# source and diagnostics pane.
#endregion

#region Design
// The choice is per circuit and holds across selections and live reloads.
#endregion

namespace TimeWarp.DevTools.Diagrams.Features.Diagrams;

partial class DiagramsState
{
  public static class ToggleSourceActionSet
  {
    public sealed class Action : IAction;

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private DiagramsState DiagramsState => Store.GetState<DiagramsState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        DiagramsState.ShowSource = !DiagramsState.ShowSource;
        return default;
      }
    }
  }
}
