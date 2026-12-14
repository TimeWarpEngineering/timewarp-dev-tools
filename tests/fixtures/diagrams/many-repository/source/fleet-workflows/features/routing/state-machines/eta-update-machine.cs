#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows;

public enum EtaUpdateState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartEtaUpdate;

public sealed record FinishEtaUpdate;

public sealed record ResetEtaUpdate;

public static class EtaUpdateMachine
{
  public static object Definition() =>
    Machine.Named<EtaUpdateState, EtaUpdateLog>("eta-update")
      .Initial(EtaUpdateState.Pending)
      .State(EtaUpdateState.Pending)
        .On<StartEtaUpdate>().GoTo(EtaUpdateState.Active).Done()
        .Done()
      .State(EtaUpdateState.Active)
        .On<FinishEtaUpdate>().GoTo(EtaUpdateState.Finished).Done()
        .On<ResetEtaUpdate>().GoTo(EtaUpdateState.Pending).Done()
        .Done()
      .State(EtaUpdateState.Finished)
        .Done()
      .Build();
}

public sealed class EtaUpdateLog;
