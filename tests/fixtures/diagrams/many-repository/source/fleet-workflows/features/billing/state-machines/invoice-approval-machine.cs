#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows;

public enum InvoiceApprovalState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartInvoiceApproval;

public sealed record FinishInvoiceApproval;

public sealed record ResetInvoiceApproval;

public static class InvoiceApprovalMachine
{
  public static object Definition() =>
    Machine.Named<InvoiceApprovalState, InvoiceApprovalLog>("invoice-approval")
      .Initial(InvoiceApprovalState.Pending)
      .State(InvoiceApprovalState.Pending)
        .On<StartInvoiceApproval>().GoTo(InvoiceApprovalState.Active).Done()
        .Done()
      .State(InvoiceApprovalState.Active)
        .On<FinishInvoiceApproval>().GoTo(InvoiceApprovalState.Finished).Done()
        .On<ResetInvoiceApproval>().GoTo(InvoiceApprovalState.Pending).Done()
        .Done()
      .State(InvoiceApprovalState.Finished)
        .Done()
      .Build();
}

public sealed class InvoiceApprovalLog;
