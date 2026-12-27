#region Purpose
// Applies a choice from the State panel's store picker: pin a store, pin untagged, or follow live.
#endregion

#region Design
// One action, so the picker never dispatches a pin and a selection reset as two steps.
// Picking a store clears the selected row because it may belong to a different store.
#endregion

namespace TimeWarp.DevTools.State.Features.Inspector;

partial class InspectorState
{
  public static class SelectStoreOptionActionSet
  {
    public sealed class Action : IAction
    {
      public Action(StoreChoice storeChoice)
      {
        StoreChoice = storeChoice;
      }

      public StoreChoice StoreChoice { get; }
    }

    public sealed class Handler(IStore store) : StateActionHandler<Action>(store)
    {
      private InspectorState InspectorState => Store.GetState<InspectorState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        InspectorState.SelectedStoreChoice = action.StoreChoice;
        InspectorState.SelectedSequence = 0;
        return default;
      }
    }
  }
}
