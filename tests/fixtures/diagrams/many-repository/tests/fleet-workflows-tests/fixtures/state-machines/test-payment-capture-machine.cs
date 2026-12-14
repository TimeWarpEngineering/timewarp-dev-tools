#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows.Tests;

public enum TestPaymentCaptureState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartTestPaymentCapture;

public sealed record FinishTestPaymentCapture;

public sealed record ResetTestPaymentCapture;

public static class TestPaymentCaptureMachine
{
  public static object Definition() =>
    Machine.Named<TestPaymentCaptureState, TestPaymentCaptureLog>("test-payment-capture")
      .Initial(TestPaymentCaptureState.Pending)
      .State(TestPaymentCaptureState.Pending)
        .On<StartTestPaymentCapture>().GoTo(TestPaymentCaptureState.Active).Done()
        .Done()
      .State(TestPaymentCaptureState.Active)
        .On<FinishTestPaymentCapture>().GoTo(TestPaymentCaptureState.Finished).Done()
        .On<ResetTestPaymentCapture>().GoTo(TestPaymentCaptureState.Pending).Done()
        .Done()
      .State(TestPaymentCaptureState.Finished)
        .Done()
      .Build();
}

public sealed class TestPaymentCaptureLog;
