#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows;

public enum LoadTenderState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartLoadTender;

public sealed record FinishLoadTender;

public sealed record ResetLoadTender;

public static class LoadTenderMachine
{
  public static object Definition() =>
    Machine.Named<LoadTenderState, LoadTenderLog>("load-tender")
      .Initial(LoadTenderState.Pending)
      .State(LoadTenderState.Pending)
        .On<StartLoadTender>().GoTo(LoadTenderState.Active).Done()
        .Done()
      .State(LoadTenderState.Active)
        .On<FinishLoadTender>().GoTo(LoadTenderState.Finished).Done()
        .On<ResetLoadTender>().GoTo(LoadTenderState.Pending).Done()
        .Done()
      .State(LoadTenderState.Finished)
        .Done()
      .Build();
}

public sealed class LoadTenderLog;
