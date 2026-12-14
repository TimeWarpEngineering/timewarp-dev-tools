#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows;

public enum DunningCycleState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartDunningCycle;

public sealed record FinishDunningCycle;

public sealed record ResetDunningCycle;

public static class DunningCycleMachine
{
  public static object Definition() =>
    Machine.Named<DunningCycleState, DunningCycleLog>("dunning-cycle")
      .Initial(DunningCycleState.Pending)
      .State(DunningCycleState.Pending)
        .On<StartDunningCycle>().GoTo(DunningCycleState.Active).Done()
        .Done()
      .State(DunningCycleState.Active)
        .On<FinishDunningCycle>().GoTo(DunningCycleState.Finished).Done()
        .On<ResetDunningCycle>().GoTo(DunningCycleState.Pending).Done()
        .Done()
      .State(DunningCycleState.Finished)
        .Done()
      .Build();
}

public sealed class DunningCycleLog;
