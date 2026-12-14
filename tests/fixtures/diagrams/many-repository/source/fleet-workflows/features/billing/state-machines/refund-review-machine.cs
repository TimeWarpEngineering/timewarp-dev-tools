#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows;

public enum RefundReviewState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartRefundReview;

public sealed record FinishRefundReview;

public sealed record ResetRefundReview;

public static class RefundReviewMachine
{
  public static object Definition() =>
    Machine.Named<RefundReviewState, RefundReviewLog>("refund-review")
      .Initial(RefundReviewState.Pending)
      .State(RefundReviewState.Pending)
        .On<StartRefundReview>().GoTo(RefundReviewState.Active).Done()
        .Done()
      .State(RefundReviewState.Active)
        .On<FinishRefundReview>().GoTo(RefundReviewState.Finished).Done()
        .On<ResetRefundReview>().GoTo(RefundReviewState.Pending).Done()
        .Done()
      .State(RefundReviewState.Finished)
        .Done()
      .Build();
}

public sealed class RefundReviewLog;
