#region Purpose
// One of the many Ramani class models that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Two classes and a composition: the Diagrams plugin reads the model from syntax and never compiles it.
#endregion

namespace Fleet.Workflows.Tests;

public static class TestShipmentOrderClassModel
{
  public static object Definition() =>
    ClassModel.Named("test-shipment-order")
      .Class("TestShipmentOrder", static root => root
        .Attribute("Id", "string")
        .Attribute("Name", "string"))
      .Class("TestShipmentOrderLine", static line => line
        .Attribute("Quantity", "int"))
      .Composition("TestShipmentOrder", "TestShipmentOrder", "1", "TestShipmentOrderLine", "Line", "0..1")
      .Build();
}
