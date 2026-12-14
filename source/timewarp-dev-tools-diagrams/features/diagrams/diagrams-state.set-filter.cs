#region Purpose
// Narrows the sidebar to the diagrams whose name or relative path holds the typed text.
#endregion

#region Design
// The page dispatches this on every keystroke; DiagramListView applies it at render. An empty text
// shows every diagram. The filter holds across selections and live reloads.
#endregion

namespace TimeWarp.DevTools.Diagrams.Features.Diagrams;

partial class DiagramsState
{
  public static class SetFilterActionSet
  {
    public sealed class Action : IAction
    {
      public Action(string filter)
      {
        Filter = filter ?? "";
      }

      public string Filter { get; }
    }

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private DiagramsState DiagramsState => Store.GetState<DiagramsState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        DiagramsState.Filter = action.Filter;
        return default;
      }
    }
  }
}
