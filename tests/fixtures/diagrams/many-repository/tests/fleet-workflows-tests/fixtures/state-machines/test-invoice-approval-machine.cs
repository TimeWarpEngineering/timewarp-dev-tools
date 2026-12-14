#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows.Tests;

public enum TestInvoiceApprovalState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartTestInvoiceApproval;

public sealed record FinishTestInvoiceApproval;

public sealed record ResetTestInvoiceApproval;

public static class TestInvoiceApprovalMachine
{
  public static object Definition() =>
    Machine.Named<TestInvoiceApprovalState, TestInvoiceApprovalLog>("test-invoice-approval")
      .Initial(TestInvoiceApprovalState.Pending)
      .State(TestInvoiceApprovalState.Pending)
        .On<StartTestInvoiceApproval>().GoTo(TestInvoiceApprovalState.Active).Done()
        .Done()
      .State(TestInvoiceApprovalState.Active)
        .On<FinishTestInvoiceApproval>().GoTo(TestInvoiceApprovalState.Finished).Done()
        .On<ResetTestInvoiceApproval>().GoTo(TestInvoiceApprovalState.Pending).Done()
        .Done()
      .State(TestInvoiceApprovalState.Finished)
        .Done()
      .Build();
}

public sealed class TestInvoiceApprovalLog;
