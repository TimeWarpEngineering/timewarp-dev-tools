#region Purpose
// One of the many Ramani class models that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Two classes and a composition: the Diagrams plugin reads the model from syntax and never compiles it.
#endregion

namespace Fleet.Domain;

public static class DriverRosterClassModel
{
  public static object Definition() =>
    ClassModel.Named("driver-roster")
      .Class("DriverRoster", static root => root
        .Attribute("Id", "string")
        .Attribute("Name", "string"))
      .Class("DriverRosterLine", static line => line
        .Attribute("Quantity", "int"))
      .Composition("DriverRoster", "DriverRoster", "1", "DriverRosterLine", "Line", "0..1")
      .Build();
}
