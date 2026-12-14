#region Purpose
// One of the many Ramani class models that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Two classes and a composition: the Diagrams plugin reads the model from syntax and never compiles it.
#endregion

namespace Fleet.Domain;

public static class BillingProfileClassModel
{
  public static object Definition() =>
    ClassModel.Named("billing-profile")
      .Class("BillingProfile", static root => root
        .Attribute("Id", "string")
        .Attribute("Name", "string"))
      .Class("BillingProfileLine", static line => line
        .Attribute("Quantity", "int"))
      .Composition("BillingProfile", "BillingProfile", "1", "BillingProfileLine", "Line", "0..1")
      .Build();
}
