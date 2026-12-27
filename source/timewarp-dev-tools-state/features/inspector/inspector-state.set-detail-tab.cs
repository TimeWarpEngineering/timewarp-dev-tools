#region Purpose
// Selects the Action, State, Diff, or Manifest tab.
#endregion

#region Design
// Page-local presentation. Does not touch InspectorLog. Unknown values are ignored so a bad dispatch
// cannot blank the pane.
#endregion

namespace TimeWarp.DevTools.State.Features.Inspector;

partial class InspectorState
{
  public static class SetDetailTabActionSet
  {
    public sealed class Action : IAction
    {
      public Action(DetailTab detailTab)
      {
        DetailTab = detailTab;
      }

      public DetailTab DetailTab { get; }
    }

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private InspectorState InspectorState => Store.GetState<InspectorState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        if (Enum.IsDefined(action.DetailTab))
        {
          InspectorState.DetailTab = action.DetailTab;
        }

        return default;
      }
    }
  }
}
