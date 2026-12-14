#region Purpose
// The door machine's states and signals.
#endregion

#region Design
// Plain types: the Diagrams plugin reads the machine from syntax, so these only name things.
#endregion

namespace Door;

public enum DoorState
{
  Closed,
  Opened,
  Locked,
}

public sealed record OpenDoor;

public sealed record CloseDoor;

public sealed record LockDoor;

public sealed record UnlockDoor;
