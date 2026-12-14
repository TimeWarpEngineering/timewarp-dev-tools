#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows;

public enum CycleCountState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartCycleCount;

public sealed record FinishCycleCount;

public sealed record ResetCycleCount;

public static class CycleCountMachine
{
  public static object Definition() =>
    Machine.Named<CycleCountState, CycleCountLog>("cycle-count")
      .Initial(CycleCountState.Pending)
      .State(CycleCountState.Pending)
        .On<StartCycleCount>().GoTo(CycleCountState.Active).Done()
        .Done()
      .State(CycleCountState.Active)
        .On<FinishCycleCount>().GoTo(CycleCountState.Finished).Done()
        .On<ResetCycleCount>().GoTo(CycleCountState.Pending).Done()
        .Done()
      .State(CycleCountState.Finished)
        .Done()
      .Build();
}

public sealed class CycleCountLog;
