#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows;

public enum CreditHoldState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartCreditHold;

public sealed record FinishCreditHold;

public sealed record ResetCreditHold;

public static class CreditHoldMachine
{
  public static object Definition() =>
    Machine.Named<CreditHoldState, CreditHoldLog>("credit-hold")
      .Initial(CreditHoldState.Pending)
      .State(CreditHoldState.Pending)
        .On<StartCreditHold>().GoTo(CreditHoldState.Active).Done()
        .Done()
      .State(CreditHoldState.Active)
        .On<FinishCreditHold>().GoTo(CreditHoldState.Finished).Done()
        .On<ResetCreditHold>().GoTo(CreditHoldState.Pending).Done()
        .Done()
      .State(CreditHoldState.Finished)
        .Done()
      .Build();
}

public sealed class CreditHoldLog;
