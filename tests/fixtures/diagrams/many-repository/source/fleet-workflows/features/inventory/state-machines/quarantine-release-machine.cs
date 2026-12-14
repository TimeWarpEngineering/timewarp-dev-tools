#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows;

public enum QuarantineReleaseState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartQuarantineRelease;

public sealed record FinishQuarantineRelease;

public sealed record ResetQuarantineRelease;

public static class QuarantineReleaseMachine
{
  public static object Definition() =>
    Machine.Named<QuarantineReleaseState, QuarantineReleaseLog>("quarantine-release")
      .Initial(QuarantineReleaseState.Pending)
      .State(QuarantineReleaseState.Pending)
        .On<StartQuarantineRelease>().GoTo(QuarantineReleaseState.Active).Done()
        .Done()
      .State(QuarantineReleaseState.Active)
        .On<FinishQuarantineRelease>().GoTo(QuarantineReleaseState.Finished).Done()
        .On<ResetQuarantineRelease>().GoTo(QuarantineReleaseState.Pending).Done()
        .Done()
      .State(QuarantineReleaseState.Finished)
        .Done()
      .Build();
}

public sealed class QuarantineReleaseLog;
