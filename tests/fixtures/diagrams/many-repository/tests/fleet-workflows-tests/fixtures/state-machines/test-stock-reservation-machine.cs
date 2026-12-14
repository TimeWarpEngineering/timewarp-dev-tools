#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows.Tests;

public enum TestStockReservationState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartTestStockReservation;

public sealed record FinishTestStockReservation;

public sealed record ResetTestStockReservation;

public static class TestStockReservationMachine
{
  public static object Definition() =>
    Machine.Named<TestStockReservationState, TestStockReservationLog>("test-stock-reservation")
      .Initial(TestStockReservationState.Pending)
      .State(TestStockReservationState.Pending)
        .On<StartTestStockReservation>().GoTo(TestStockReservationState.Active).Done()
        .Done()
      .State(TestStockReservationState.Active)
        .On<FinishTestStockReservation>().GoTo(TestStockReservationState.Finished).Done()
        .On<ResetTestStockReservation>().GoTo(TestStockReservationState.Pending).Done()
        .Done()
      .State(TestStockReservationState.Finished)
        .Done()
      .Build();
}

public sealed class TestStockReservationLog;
