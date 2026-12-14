#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows;

public enum WarrantyClaimState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartWarrantyClaim;

public sealed record FinishWarrantyClaim;

public sealed record ResetWarrantyClaim;

public static class WarrantyClaimMachine
{
  public static object Definition() =>
    Machine.Named<WarrantyClaimState, WarrantyClaimLog>("warranty-claim")
      .Initial(WarrantyClaimState.Pending)
      .State(WarrantyClaimState.Pending)
        .On<StartWarrantyClaim>().GoTo(WarrantyClaimState.Active).Done()
        .Done()
      .State(WarrantyClaimState.Active)
        .On<FinishWarrantyClaim>().GoTo(WarrantyClaimState.Finished).Done()
        .On<ResetWarrantyClaim>().GoTo(WarrantyClaimState.Pending).Done()
        .Done()
      .State(WarrantyClaimState.Finished)
        .Done()
      .Build();
}

public sealed class WarrantyClaimLog;
