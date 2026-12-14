#region Purpose
// Hides or shows the models read from test code (a relative path under a tests folder).
#endregion

#region Design
// On by default, so a repository's test models do not flood its production ones; the sidebar prints
// how many it hides. The choice is per circuit and holds across selections and live reloads.
#endregion

namespace TimeWarp.DevTools.Diagrams.Features.Diagrams;

partial class DiagramsState
{
  public static class ToggleTestModelsActionSet
  {
    public sealed class Action : IAction;

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private DiagramsState DiagramsState => Store.GetState<DiagramsState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        DiagramsState.HideTestModels = !DiagramsState.HideTestModels;
        return default;
      }
    }
  }
}
