#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows;

public enum StockReservationState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartStockReservation;

public sealed record FinishStockReservation;

public sealed record ResetStockReservation;

public static class StockReservationMachine
{
  public static object Definition() =>
    Machine.Named<StockReservationState, StockReservationLog>("stock-reservation")
      .Initial(StockReservationState.Pending)
      .State(StockReservationState.Pending)
        .On<StartStockReservation>().GoTo(StockReservationState.Active).Done()
        .Done()
      .State(StockReservationState.Active)
        .On<FinishStockReservation>().GoTo(StockReservationState.Finished).Done()
        .On<ResetStockReservation>().GoTo(StockReservationState.Pending).Done()
        .Done()
      .State(StockReservationState.Finished)
        .Done()
      .Build();
}

public sealed class StockReservationLog;
