#region Purpose
// One of the many Ramani class models that fill the Diagrams sidebar in the many-repository fixture.
#endregion

#region Design
// Two classes and a composition: the Diagrams plugin reads the model from syntax and never compiles it.
#endregion

namespace Fleet.Domain;

public static class ServiceContractClassModel
{
  public static object Definition() =>
    ClassModel.Named("service-contract")
      .Class("ServiceContract", static root => root
        .Attribute("Id", "string")
        .Attribute("Name", "string"))
      .Class("ServiceContractLine", static line => line
        .Attribute("Quantity", "int"))
      .Composition("ServiceContract", "ServiceContract", "1", "ServiceContractLine", "Line", "0..1")
      .Build();
}
