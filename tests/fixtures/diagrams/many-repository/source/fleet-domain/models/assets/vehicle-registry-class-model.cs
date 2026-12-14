#region Purpose
// One of the many Ramani class models that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Two classes and a composition: the Diagrams plugin reads the model from syntax and never compiles it.
#endregion

namespace Fleet.Domain;

public static class VehicleRegistryClassModel
{
  public static object Definition() =>
    ClassModel.Named("vehicle-registry")
      .Class("VehicleRegistry", static root => root
        .Attribute("Id", "string")
        .Attribute("Name", "string"))
      .Class("VehicleRegistryLine", static line => line
        .Attribute("Quantity", "int"))
      .Composition("VehicleRegistry", "VehicleRegistry", "1", "VehicleRegistryLine", "Line", "0..1")
      .Build();
}
