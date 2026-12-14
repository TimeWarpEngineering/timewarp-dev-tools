#region Purpose
// One of the many Ramani state machines that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Three states and three signals: the Diagrams plugin reads the machine from syntax, so the types only name things.
#endregion

namespace Fleet.Workflows;

public enum GeofenceAlertState
{
  Pending,
  Active,
  Finished,
}

public sealed record StartGeofenceAlert;

public sealed record FinishGeofenceAlert;

public sealed record ResetGeofenceAlert;

public static class GeofenceAlertMachine
{
  public static object Definition() =>
    Machine.Named<GeofenceAlertState, GeofenceAlertLog>("geofence-alert")
      .Initial(GeofenceAlertState.Pending)
      .State(GeofenceAlertState.Pending)
        .On<StartGeofenceAlert>().GoTo(GeofenceAlertState.Active).Done()
        .Done()
      .State(GeofenceAlertState.Active)
        .On<FinishGeofenceAlert>().GoTo(GeofenceAlertState.Finished).Done()
        .On<ResetGeofenceAlert>().GoTo(GeofenceAlertState.Pending).Done()
        .Done()
      .State(GeofenceAlertState.Finished)
        .Done()
      .Build();
}

public sealed class GeofenceAlertLog;
