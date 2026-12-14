#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows;

public enum OvertimeApprovalState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartOvertimeApproval;

public sealed record FinishOvertimeApproval;

public sealed record ResetOvertimeApproval;

public static class OvertimeApprovalMachine
{
  public static object Definition() =>
    Machine.Named<OvertimeApprovalState, OvertimeApprovalLog>("overtime-approval")
      .Initial(OvertimeApprovalState.Pending)
      .State(OvertimeApprovalState.Pending)
        .On<StartOvertimeApproval>().GoTo(OvertimeApprovalState.Active).Done()
        .Done()
      .State(OvertimeApprovalState.Active)
        .On<FinishOvertimeApproval>().GoTo(OvertimeApprovalState.Finished).Done()
        .On<ResetOvertimeApproval>().GoTo(OvertimeApprovalState.Pending).Done()
        .Done()
      .State(OvertimeApprovalState.Finished)
        .Done()
      .Build();
}

public sealed class OvertimeApprovalLog;
