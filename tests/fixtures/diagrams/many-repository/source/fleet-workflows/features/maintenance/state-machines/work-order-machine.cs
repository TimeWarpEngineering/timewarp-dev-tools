#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows;

public enum WorkOrderState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartWorkOrder;

public sealed record FinishWorkOrder;

public sealed record ResetWorkOrder;

public static class WorkOrderMachine
{
  public static object Definition() =>
    Machine.Named<WorkOrderState, WorkOrderLog>("work-order")
      .Initial(WorkOrderState.Pending)
      .State(WorkOrderState.Pending)
        .On<StartWorkOrder>().GoTo(WorkOrderState.Active).Done()
        .Done()
      .State(WorkOrderState.Active)
        .On<FinishWorkOrder>().GoTo(WorkOrderState.Finished).Done()
        .On<ResetWorkOrder>().GoTo(WorkOrderState.Pending).Done()
        .Done()
      .State(WorkOrderState.Finished)
        .Done()
      .Build();
}

public sealed class WorkOrderLog;
