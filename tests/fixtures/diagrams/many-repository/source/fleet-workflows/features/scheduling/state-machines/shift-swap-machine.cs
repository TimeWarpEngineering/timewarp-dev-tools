#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows;

public enum ShiftSwapState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartShiftSwap;

public sealed record FinishShiftSwap;

public sealed record ResetShiftSwap;

public static class ShiftSwapMachine
{
  public static object Definition() =>
    Machine.Named<ShiftSwapState, ShiftSwapLog>("shift-swap")
      .Initial(ShiftSwapState.Pending)
      .State(ShiftSwapState.Pending)
        .On<StartShiftSwap>().GoTo(ShiftSwapState.Active).Done()
        .Done()
      .State(ShiftSwapState.Active)
        .On<FinishShiftSwap>().GoTo(ShiftSwapState.Finished).Done()
        .On<ResetShiftSwap>().GoTo(ShiftSwapState.Pending).Done()
        .Done()
      .State(ShiftSwapState.Finished)
        .Done()
      .Build();
}

public sealed class ShiftSwapLog;
