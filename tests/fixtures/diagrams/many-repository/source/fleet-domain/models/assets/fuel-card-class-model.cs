#region Purpose
// One of the many Ramani class models that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Two classes and a composition: the Diagrams plugin reads the model from syntax and never compiles it.
#endregion

namespace Fleet.Domain;

public static class FuelCardClassModel
{
  public static object Definition() =>
    ClassModel.Named("fuel-card")
      .Class("FuelCard", static root => root
        .Attribute("Id", "string")
        .Attribute("Name", "string"))
      .Class("FuelCardLine", static line => line
        .Attribute("Quantity", "int"))
      .Composition("FuelCard", "FuelCard", "1", "FuelCardLine", "Line", "0..1")
      .Build();
}
