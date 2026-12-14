#region Purpose
// A Ramani state machine the Diagrams plugin finds, draws, and redraws when this file changes.
#endregion

#region Design
// Three states, an initial state, guarded and plain transitions, an entry behavior and a refusal.
#endregion

namespace Door;

public static class DoorMachine
{
  public static object Definition() =>
    Machine.Named<DoorState, DoorLog>("door")
      .Initial(DoorState.Closed)
      .State(DoorState.Closed)
        .On<OpenDoor>().GoTo(DoorState.Opened).Done()
        .On<LockDoor>().When(static (log, _) => log.CanLock).GoTo(DoorState.Locked).Done()
        .Refuse<CloseDoor>("the door is already closed")
        .Done()
      .State(DoorState.Opened)
        .Entry(static log => log.Add("opened"))
        .On<CloseDoor>().GoTo(DoorState.Closed).Done()
        .Done()
      .State(DoorState.Locked)
        .On<UnlockDoor>().GoTo(DoorState.Closed).Done()
        .Done()
      .Build();
}

public sealed class DoorLog
{
  public bool CanLock { get; set; } = true;

  public void Add(string entry) => _ = entry;
}
