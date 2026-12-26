#region Purpose
// Pauses or resumes capture into the displayed log.
#endregion

#region Design
// InspectorLog owns the process-wide pause flag shared by all circuits. Resume
// moves the buffer onto the visible list atomically inside SetPaused(false). The handler bumps Revision
// so the circuit re-renders even when SetPaused raises Changed on this same turn.
#endregion

namespace TimeWarp.DevTools.State.Features.Inspector;

partial class InspectorState
{
  public static class TogglePauseActionSet
  {
    public sealed class Action : IAction;

    public sealed class Handler(IStore store, InspectorLog inspectorLog) : StateActionHandler<Action>(store)
    {
      private InspectorState InspectorState => Store.GetState<InspectorState>();

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        inspectorLog.SetPaused(!inspectorLog.IsPaused);
        InspectorState.Revision++;
        return default;
      }
    }
  }
}
