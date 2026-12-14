#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows;

public enum PickupWindowState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartPickupWindow;

public sealed record FinishPickupWindow;

public sealed record ResetPickupWindow;

public static class PickupWindowMachine
{
  public static object Definition() =>
    Machine.Named<PickupWindowState, PickupWindowLog>("pickup-window")
      .Initial(PickupWindowState.Pending)
      .State(PickupWindowState.Pending)
        .On<StartPickupWindow>().GoTo(PickupWindowState.Active).Done()
        .Done()
      .State(PickupWindowState.Active)
        .On<FinishPickupWindow>().GoTo(PickupWindowState.Finished).Done()
        .On<ResetPickupWindow>().GoTo(PickupWindowState.Pending).Done()
        .Done()
      .State(PickupWindowState.Finished)
        .Done()
      .Build();
}

public sealed class PickupWindowLog;
