#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows;

public enum DeliveryConfirmationState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartDeliveryConfirmation;

public sealed record FinishDeliveryConfirmation;

public sealed record ResetDeliveryConfirmation;

public static class DeliveryConfirmationMachine
{
  public static object Definition() =>
    Machine.Named<DeliveryConfirmationState, DeliveryConfirmationLog>("delivery-confirmation")
      .Initial(DeliveryConfirmationState.Pending)
      .State(DeliveryConfirmationState.Pending)
        .On<StartDeliveryConfirmation>().GoTo(DeliveryConfirmationState.Active).Done()
        .Done()
      .State(DeliveryConfirmationState.Active)
        .On<FinishDeliveryConfirmation>().GoTo(DeliveryConfirmationState.Finished).Done()
        .On<ResetDeliveryConfirmation>().GoTo(DeliveryConfirmationState.Pending).Done()
        .Done()
      .State(DeliveryConfirmationState.Finished)
        .Done()
      .Build();
}

public sealed class DeliveryConfirmationLog;
