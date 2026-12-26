#region Purpose
// Everything the page shows for one repository: its diagrams, grouped by kind, and load notes.
#endregion

#region Design
// DiagramWorkspace replaces the immutable catalog on load or live reload. A higher Version
// identifies a newer snapshot. All files in a live reload batch share one version.
// HasModelDiagrams drives the empty state: it is true when any entry was read from a C# file, not
// from the solution. Groups orders the kinds by DiagramKind.Order, then Slug.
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
  [CloneShared]
  internal ImmutableArray<Compilation> Compilations { get; init; } = [];

  public ImmutableArray<string> ProjectPaths { get; init; } = [];

  public string? LiveReloadMessage { get; init; }

  public bool HasModelDiagrams => Entries.Any(diagramEntry => !diagramEntry.IsSolutionDiagram);

  public DiagramEntry? Find(string? id) =>
    id is null ? null : Entries.FirstOrDefault(diagramEntry => string.Equals(diagramEntry.Id, id, StringComparison.Ordinal));

  public IEnumerable<IGrouping<DiagramKind, DiagramEntry>> Groups() =>
    Entries.OrderBy(diagramEntry => diagramEntry.DiagramKind.Order)
      .ThenBy(diagramEntry => diagramEntry.DiagramKind.Slug, StringComparer.Ordinal)
      .ThenBy(diagramEntry => diagramEntry.Name, StringComparer.Ordinal)
      .GroupBy(diagramEntry => diagramEntry.DiagramKind);
}

public sealed record DiagramCatalogResult(string? RepositoryRoot, string? Message, DiagramCatalog? DiagramCatalog)
{
  internal long Generation { get; init; }

  public static DiagramCatalogResult FromMessage(string? repositoryRoot, string message) => new(repositoryRoot, message, null);
}
