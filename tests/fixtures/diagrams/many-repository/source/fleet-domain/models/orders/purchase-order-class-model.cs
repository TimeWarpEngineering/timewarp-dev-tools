#region Purpose
// One of the many Ramani class models that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Two classes and a composition: the Diagrams plugin reads the model from syntax and never compiles it.
#endregion

namespace Fleet.Domain;

public static class PurchaseOrderClassModel
{
  public static object Definition() =>
    ClassModel.Named("purchase-order")
      .Class("PurchaseOrder", static root => root
        .Attribute("Id", "string")
        .Attribute("Name", "string"))
      .Class("PurchaseOrderLine", static line => line
        .Attribute("Quantity", "int"))
      .Composition("PurchaseOrder", "PurchaseOrder", "1", "PurchaseOrderLine", "Line", "0..1")
      .Build();
}
