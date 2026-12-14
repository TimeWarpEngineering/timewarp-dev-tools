#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows;

public enum InspectionScheduleState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartInspectionSchedule;

public sealed record FinishInspectionSchedule;

public sealed record ResetInspectionSchedule;

public static class InspectionScheduleMachine
{
  public static object Definition() =>
    Machine.Named<InspectionScheduleState, InspectionScheduleLog>("inspection-schedule")
      .Initial(InspectionScheduleState.Pending)
      .State(InspectionScheduleState.Pending)
        .On<StartInspectionSchedule>().GoTo(InspectionScheduleState.Active).Done()
        .Done()
      .State(InspectionScheduleState.Active)
        .On<FinishInspectionSchedule>().GoTo(InspectionScheduleState.Finished).Done()
        .On<ResetInspectionSchedule>().GoTo(InspectionScheduleState.Pending).Done()
        .Done()
      .State(InspectionScheduleState.Finished)
        .Done()
      .Build();
}

public sealed class InspectionScheduleLog;
