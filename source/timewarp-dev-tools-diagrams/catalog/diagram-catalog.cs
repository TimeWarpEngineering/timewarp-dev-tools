#region Purpose
// Everything the page shows for one repository: its diagrams, grouped by kind, and load notes.
#endregion

#region Design
// Immutable. DiagramWorkspace swaps in a new catalog after each load or live reload, and Version
// grows by one each time, so the page can tell a newer catalog from the one it shows.
// HasRamaniModels drives the empty state: the observed package diagram is always there for a .slnx.
#endregion

namespace TimeWarp.DevTools.Diagrams.Catalog;

public sealed record DiagramCatalog
(
  string RepositoryRoot,
  string Source,
  ImmutableArray<DiagramEntry> Entries,
  ImmutableArray<string> WorkspaceDiagnostics,
  TimeSpan LoadTime,
  long Version
)
{
  public ImmutableArray<string> ProjectPaths { get; init; } = [];

  public string? LiveReloadMessage { get; init; }

  public bool HasRamaniModels => Entries.Any(diagramEntry => DiagramKinds.IsRamani(diagramEntry.DiagramKind));

  public DiagramEntry? Find(string? id) =>
    id is null ? null : Entries.FirstOrDefault(diagramEntry => string.Equals(diagramEntry.Id, id, StringComparison.Ordinal));

  public IEnumerable<IGrouping<DiagramKind, DiagramEntry>> Groups() =>
    Entries.OrderBy(diagramEntry => diagramEntry.DiagramKind)
      .ThenBy(diagramEntry => diagramEntry.Name, StringComparer.Ordinal)
      .GroupBy(diagramEntry => diagramEntry.DiagramKind);
}

public sealed record DiagramCatalogResult(string? RepositoryRoot, string? Message, DiagramCatalog? DiagramCatalog)
{
  public static DiagramCatalogResult FromMessage(string? repositoryRoot, string message) => new(repositoryRoot, message, null);
}
