#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows;

public enum DetourApprovalState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartDetourApproval;

public sealed record FinishDetourApproval;

public sealed record ResetDetourApproval;

public static class DetourApprovalMachine
{
  public static object Definition() =>
    Machine.Named<DetourApprovalState, DetourApprovalLog>("detour-approval")
      .Initial(DetourApprovalState.Pending)
      .State(DetourApprovalState.Pending)
        .On<StartDetourApproval>().GoTo(DetourApprovalState.Active).Done()
        .Done()
      .State(DetourApprovalState.Active)
        .On<FinishDetourApproval>().GoTo(DetourApprovalState.Finished).Done()
        .On<ResetDetourApproval>().GoTo(DetourApprovalState.Pending).Done()
        .Done()
      .State(DetourApprovalState.Finished)
        .Done()
      .Build();
}

public sealed class DetourApprovalLog;
