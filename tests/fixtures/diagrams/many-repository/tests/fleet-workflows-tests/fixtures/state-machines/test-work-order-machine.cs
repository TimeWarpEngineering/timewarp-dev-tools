#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows.Tests;

public enum TestWorkOrderState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartTestWorkOrder;

public sealed record FinishTestWorkOrder;

public sealed record ResetTestWorkOrder;

public static class TestWorkOrderMachine
{
  public static object Definition() =>
    Machine.Named<TestWorkOrderState, TestWorkOrderLog>("test-work-order")
      .Initial(TestWorkOrderState.Pending)
      .State(TestWorkOrderState.Pending)
        .On<StartTestWorkOrder>().GoTo(TestWorkOrderState.Active).Done()
        .Done()
      .State(TestWorkOrderState.Active)
        .On<FinishTestWorkOrder>().GoTo(TestWorkOrderState.Finished).Done()
        .On<ResetTestWorkOrder>().GoTo(TestWorkOrderState.Pending).Done()
        .Done()
      .State(TestWorkOrderState.Finished)
        .Done()
      .Build();
}

public sealed class TestWorkOrderLog;
