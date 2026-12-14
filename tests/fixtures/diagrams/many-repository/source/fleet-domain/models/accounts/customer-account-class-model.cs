#region Purpose
// One of the many Ramani class models that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Two classes and a composition: the Diagrams plugin reads the model from syntax and never compiles it.
#endregion

namespace Fleet.Domain;

public static class CustomerAccountClassModel
{
  public static object Definition() =>
    ClassModel.Named("customer-account")
      .Class("CustomerAccount", static root => root
        .Attribute("Id", "string")
        .Attribute("Name", "string"))
      .Class("CustomerAccountLine", static line => line
        .Attribute("Quantity", "int"))
      .Composition("CustomerAccount", "CustomerAccount", "1", "CustomerAccountLine", "Line", "0..1")
      .Build();
}
