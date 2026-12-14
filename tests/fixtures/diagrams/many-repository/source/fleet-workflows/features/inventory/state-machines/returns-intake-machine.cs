#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows;

public enum ReturnsIntakeState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartReturnsIntake;

public sealed record FinishReturnsIntake;

public sealed record ResetReturnsIntake;

public static class ReturnsIntakeMachine
{
  public static object Definition() =>
    Machine.Named<ReturnsIntakeState, ReturnsIntakeLog>("returns-intake")
      .Initial(ReturnsIntakeState.Pending)
      .State(ReturnsIntakeState.Pending)
        .On<StartReturnsIntake>().GoTo(ReturnsIntakeState.Active).Done()
        .Done()
      .State(ReturnsIntakeState.Active)
        .On<FinishReturnsIntake>().GoTo(ReturnsIntakeState.Finished).Done()
        .On<ResetReturnsIntake>().GoTo(ReturnsIntakeState.Pending).Done()
        .Done()
      .State(ReturnsIntakeState.Finished)
        .Done()
      .Build();
}

public sealed class ReturnsIntakeLog;
