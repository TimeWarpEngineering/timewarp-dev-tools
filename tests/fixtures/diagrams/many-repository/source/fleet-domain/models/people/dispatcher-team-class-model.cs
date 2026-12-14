#region Purpose
// One of the many Ramani class models that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Two classes and a composition: the Diagrams plugin reads the model from syntax and never compiles it.
#endregion

namespace Fleet.Domain;

public static class DispatcherTeamClassModel
{
  public static object Definition() =>
    ClassModel.Named("dispatcher-team")
      .Class("DispatcherTeam", static root => root
        .Attribute("Id", "string")
        .Attribute("Name", "string"))
      .Class("DispatcherTeamLine", static line => line
        .Attribute("Quantity", "int"))
      .Composition("DispatcherTeam", "DispatcherTeam", "1", "DispatcherTeamLine", "Line", "0..1")
      .Build();
}
