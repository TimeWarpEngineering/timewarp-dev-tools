#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows;

public enum PartsRequestState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartPartsRequest;

public sealed record FinishPartsRequest;

public sealed record ResetPartsRequest;

public static class PartsRequestMachine
{
  public static object Definition() =>
    Machine.Named<PartsRequestState, PartsRequestLog>("parts-request")
      .Initial(PartsRequestState.Pending)
      .State(PartsRequestState.Pending)
        .On<StartPartsRequest>().GoTo(PartsRequestState.Active).Done()
        .Done()
      .State(PartsRequestState.Active)
        .On<FinishPartsRequest>().GoTo(PartsRequestState.Finished).Done()
        .On<ResetPartsRequest>().GoTo(PartsRequestState.Pending).Done()
        .Done()
      .State(PartsRequestState.Finished)
        .Done()
      .Build();
}

public sealed class PartsRequestLog;
