#region Purpose
// Collapses or expands one kind's group of diagrams in the sidebar.
#endregion

#region Design
// Every group starts expanded. The page renders each group as a details element whose open
// attribute follows CollapsedKinds, and its summary click dispatches this instead of the native
// toggle, so a re-render never undoes the choice.
#endregion

namespace TimeWarp.DevTools.Diagrams.Features.Diagrams;

partial class DiagramsState
{
  public static class ToggleKindGroupActionSet
  {
    public sealed class Action : IAction
    {
      public Action(DiagramKind diagramKind)
      {
        DiagramKind = diagramKind;
      }

      public DiagramKind DiagramKind { get; }
    }

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private DiagramsState DiagramsState => Store.GetState<DiagramsState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        ImmutableHashSet<DiagramKind> collapsedKinds = DiagramsState.CollapsedKinds;
        DiagramsState.CollapsedKinds = collapsedKinds.Contains(action.DiagramKind)
          ? collapsedKinds.Remove(action.DiagramKind)
          : collapsedKinds.Add(action.DiagramKind);
        return default;
      }
    }
  }
}
