#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows;

public enum TimeOffRequestState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartTimeOffRequest;

public sealed record FinishTimeOffRequest;

public sealed record ResetTimeOffRequest;

public static class TimeOffRequestMachine
{
  public static object Definition() =>
    Machine.Named<TimeOffRequestState, TimeOffRequestLog>("time-off-request")
      .Initial(TimeOffRequestState.Pending)
      .State(TimeOffRequestState.Pending)
        .On<StartTimeOffRequest>().GoTo(TimeOffRequestState.Active).Done()
        .Done()
      .State(TimeOffRequestState.Active)
        .On<FinishTimeOffRequest>().GoTo(TimeOffRequestState.Finished).Done()
        .On<ResetTimeOffRequest>().GoTo(TimeOffRequestState.Pending).Done()
        .Done()
      .State(TimeOffRequestState.Finished)
        .Done()
      .Build();
}

public sealed class TimeOffRequestLog;
