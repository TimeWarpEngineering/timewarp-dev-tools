#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows;

public enum ReplenishmentOrderState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartReplenishmentOrder;

public sealed record FinishReplenishmentOrder;

public sealed record ResetReplenishmentOrder;

public static class ReplenishmentOrderMachine
{
  public static object Definition() =>
    Machine.Named<ReplenishmentOrderState, ReplenishmentOrderLog>("replenishment-order")
      .Initial(ReplenishmentOrderState.Pending)
      .State(ReplenishmentOrderState.Pending)
        .On<StartReplenishmentOrder>().GoTo(ReplenishmentOrderState.Active).Done()
        .Done()
      .State(ReplenishmentOrderState.Active)
        .On<FinishReplenishmentOrder>().GoTo(ReplenishmentOrderState.Finished).Done()
        .On<ResetReplenishmentOrder>().GoTo(ReplenishmentOrderState.Pending).Done()
        .Done()
      .State(ReplenishmentOrderState.Finished)
        .Done()
      .Build();
}

public sealed class ReplenishmentOrderLog;
