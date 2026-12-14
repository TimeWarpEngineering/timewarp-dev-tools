#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows;

public enum DriverAssignmentState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartDriverAssignment;

public sealed record FinishDriverAssignment;

public sealed record ResetDriverAssignment;

public static class DriverAssignmentMachine
{
  public static object Definition() =>
    Machine.Named<DriverAssignmentState, DriverAssignmentLog>("driver-assignment")
      .Initial(DriverAssignmentState.Pending)
      .State(DriverAssignmentState.Pending)
        .On<StartDriverAssignment>().GoTo(DriverAssignmentState.Active).Done()
        .Done()
      .State(DriverAssignmentState.Active)
        .On<FinishDriverAssignment>().GoTo(DriverAssignmentState.Finished).Done()
        .On<ResetDriverAssignment>().GoTo(DriverAssignmentState.Pending).Done()
        .Done()
      .State(DriverAssignmentState.Finished)
        .Done()
      .Build();
}

public sealed class DriverAssignmentLog;
