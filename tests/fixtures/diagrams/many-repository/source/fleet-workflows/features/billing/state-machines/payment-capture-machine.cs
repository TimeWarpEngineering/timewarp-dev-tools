#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows;

public enum PaymentCaptureState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartPaymentCapture;

public sealed record FinishPaymentCapture;

public sealed record ResetPaymentCapture;

public static class PaymentCaptureMachine
{
  public static object Definition() =>
    Machine.Named<PaymentCaptureState, PaymentCaptureLog>("payment-capture")
      .Initial(PaymentCaptureState.Pending)
      .State(PaymentCaptureState.Pending)
        .On<StartPaymentCapture>().GoTo(PaymentCaptureState.Active).Done()
        .Done()
      .State(PaymentCaptureState.Active)
        .On<FinishPaymentCapture>().GoTo(PaymentCaptureState.Finished).Done()
        .On<ResetPaymentCapture>().GoTo(PaymentCaptureState.Pending).Done()
        .Done()
      .State(PaymentCaptureState.Finished)
        .Done()
      .Build();
}

public sealed class PaymentCaptureLog;
