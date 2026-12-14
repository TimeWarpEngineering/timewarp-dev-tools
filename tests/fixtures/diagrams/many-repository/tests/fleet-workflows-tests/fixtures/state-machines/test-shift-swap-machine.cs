#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows.Tests;

public enum TestShiftSwapState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartTestShiftSwap;

public sealed record FinishTestShiftSwap;

public sealed record ResetTestShiftSwap;

public static class TestShiftSwapMachine
{
  public static object Definition() =>
    Machine.Named<TestShiftSwapState, TestShiftSwapLog>("test-shift-swap")
      .Initial(TestShiftSwapState.Pending)
      .State(TestShiftSwapState.Pending)
        .On<StartTestShiftSwap>().GoTo(TestShiftSwapState.Active).Done()
        .Done()
      .State(TestShiftSwapState.Active)
        .On<FinishTestShiftSwap>().GoTo(TestShiftSwapState.Finished).Done()
        .On<ResetTestShiftSwap>().GoTo(TestShiftSwapState.Pending).Done()
        .Done()
      .State(TestShiftSwapState.Finished)
        .Done()
      .Build();
}

public sealed class TestShiftSwapLog;
