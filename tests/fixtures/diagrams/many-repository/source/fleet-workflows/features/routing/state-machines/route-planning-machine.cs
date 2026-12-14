#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows;

public enum RoutePlanningState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartRoutePlanning;

public sealed record FinishRoutePlanning;

public sealed record ResetRoutePlanning;

public static class RoutePlanningMachine
{
  public static object Definition() =>
    Machine.Named<RoutePlanningState, RoutePlanningLog>("route-planning")
      .Initial(RoutePlanningState.Pending)
      .State(RoutePlanningState.Pending)
        .On<StartRoutePlanning>().GoTo(RoutePlanningState.Active).Done()
        .Done()
      .State(RoutePlanningState.Active)
        .On<FinishRoutePlanning>().GoTo(RoutePlanningState.Finished).Done()
        .On<ResetRoutePlanning>().GoTo(RoutePlanningState.Pending).Done()
        .Done()
      .State(RoutePlanningState.Finished)
        .Done()
      .Build();
}

public sealed class RoutePlanningLog;
