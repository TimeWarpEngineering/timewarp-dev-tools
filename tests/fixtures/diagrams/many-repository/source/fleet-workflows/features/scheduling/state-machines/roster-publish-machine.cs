#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows;

public enum RosterPublishState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartRosterPublish;

public sealed record FinishRosterPublish;

public sealed record ResetRosterPublish;

public static class RosterPublishMachine
{
  public static object Definition() =>
    Machine.Named<RosterPublishState, RosterPublishLog>("roster-publish")
      .Initial(RosterPublishState.Pending)
      .State(RosterPublishState.Pending)
        .On<StartRosterPublish>().GoTo(RosterPublishState.Active).Done()
        .Done()
      .State(RosterPublishState.Active)
        .On<FinishRosterPublish>().GoTo(RosterPublishState.Finished).Done()
        .On<ResetRosterPublish>().GoTo(RosterPublishState.Pending).Done()
        .Done()
      .State(RosterPublishState.Finished)
        .Done()
      .Build();
}

public sealed class RosterPublishLog;
