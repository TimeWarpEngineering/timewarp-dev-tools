#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows.Tests;

public enum TestRoutePlanningState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartTestRoutePlanning;

public sealed record FinishTestRoutePlanning;

public sealed record ResetTestRoutePlanning;

public static class TestRoutePlanningMachine
{
  public static object Definition() =>
    Machine.Named<TestRoutePlanningState, TestRoutePlanningLog>("test-route-planning")
      .Initial(TestRoutePlanningState.Pending)
      .State(TestRoutePlanningState.Pending)
        .On<StartTestRoutePlanning>().GoTo(TestRoutePlanningState.Active).Done()
        .Done()
      .State(TestRoutePlanningState.Active)
        .On<FinishTestRoutePlanning>().GoTo(TestRoutePlanningState.Finished).Done()
        .On<ResetTestRoutePlanning>().GoTo(TestRoutePlanningState.Pending).Done()
        .Done()
      .State(TestRoutePlanningState.Finished)
        .Done()
      .Build();
}

public sealed class TestRoutePlanningLog;
