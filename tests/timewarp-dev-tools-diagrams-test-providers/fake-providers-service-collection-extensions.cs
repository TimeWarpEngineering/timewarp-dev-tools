#region Purpose
// One call that registers every fake diagram provider.
#endregion

#region Design
// Test hosts and bUnit contexts call AddFakeDiagramProviders after AddTimeWarpDevTools; it uses the
// same AddDiagramModelReader and AddSolutionDiagramReader a real provider package would.
#endregion

namespace TimeWarp.DevTools.Diagrams.TestProviders;

public static class FakeProvidersServiceCollectionExtensions
{
  public static IServiceCollection AddFakeDiagramProviders(this IServiceCollection serviceCollection)
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    return serviceCollection
      .AddSolutionDiagramReader<FakeObservedPackageReader>()
      .AddDiagramModelReader<FakeStateMachineReader>()
      .AddDiagramModelReader<FakeClassModelReader>();
  }
}
