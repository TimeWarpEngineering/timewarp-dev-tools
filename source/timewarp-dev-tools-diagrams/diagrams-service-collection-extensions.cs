#region Purpose
// Registration helpers a diagram provider package uses to plug its readers into the Diagrams plugin.
#endregion

#region Design
// A provider lives in the domain repository that owns the model it draws (RFC task 017, rule 1A):
// timewarp-ramani for state machines and class models, timewarp-muundo for the package diagram. It
// references this package, implements IDiagramModelReader or ISolutionDiagramReader, and exposes one
// extension that calls these. TryAddEnumerable keeps one registration per reader type, so a provider
// added twice draws once. Order of registration does not matter: DiagramKind.Order places the groups.
#endregion

namespace TimeWarp.DevTools.Diagrams;

public static class DiagramsServiceCollectionExtensions
{
  public static IServiceCollection AddDiagramModelReader<TDiagramModelReader>(this IServiceCollection serviceCollection)
    where TDiagramModelReader : class, IDiagramModelReader
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    serviceCollection.TryAddEnumerable(ServiceDescriptor.Singleton<IDiagramModelReader, TDiagramModelReader>());
    return serviceCollection;
  }

  public static IServiceCollection AddSolutionDiagramReader<TSolutionDiagramReader>(this IServiceCollection serviceCollection)
    where TSolutionDiagramReader : class, ISolutionDiagramReader
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    serviceCollection.TryAddEnumerable(ServiceDescriptor.Singleton<ISolutionDiagramReader, TSolutionDiagramReader>());
    return serviceCollection;
  }
}
