#region Purpose
// One of the many Ramani class models that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Two classes and a composition: the Diagrams plugin reads the model from syntax and never compiles it.
#endregion

namespace Fleet.Workflows.Tests;

public static class TestVehicleRegistryClassModel
{
  public static object Definition() =>
    ClassModel.Named("test-vehicle-registry")
      .Class("TestVehicleRegistry", static root => root
        .Attribute("Id", "string")
        .Attribute("Name", "string"))
      .Class("TestVehicleRegistryLine", static line => line
        .Attribute("Quantity", "int"))
      .Composition("TestVehicleRegistry", "TestVehicleRegistry", "1", "TestVehicleRegistryLine", "Line", "0..1")
      .Build();
}
