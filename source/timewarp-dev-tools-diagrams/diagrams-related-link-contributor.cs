#region Purpose
// Diagrams' answer to the Repo Explorer's type and slice panes: the "Diagrams" group of links to the
// diagrams that draw a type or that a slice's folders declare.
#endregion

#region Design
// Task 029. Registered by DiagramsPlugin (TryAddEnumerable, a singleton), so the Repo Explorer asks it
// through IRelatedLinkContributor and never references this assembly. The catalog is DiagramWorkspace's,
// the one the Diagrams page draws: GetLinksAsync starts its load when nothing has (GetAsync) and
// follows a later Open (LatestAsync). A type's links need the Repo Explorer's map as well, for task
// 028's rule (RepositoryExplorer, the same singleton the Repo Explorer page reads). The rules are
// DiagramRelatedLinks. A request for another repository than the catalog's, or a map of another
// repository (DiagramTypeLink.IsSameRepository), answers with no links, and so does a load that
// brought only a message for no repository (none configured) or for another one. A load of the
// repository on screen that brought only a message (it threw, its loader failed, it has no .slnx)
// throws with that message, so the Repo Explorer shows the group's failure note instead of
// silently dropping the group. Roots compare as DiagramTypeLink compares them.
// LinksChanged fires when the workspace's live reload replaces the catalog (CatalogChanged), and
// when a load this contributor awaited finishes after it was asked: the Repo Explorer gives up on a
// slow answer after its time-out and shows a note, so the finished load makes it ask again. Both run
// on worker threads; the Repo Explorer page marshals them onto its circuit. Dispose unsubscribes;
// the container disposes this singleton at shutdown.
#endregion

namespace TimeWarp.DevTools.Diagrams;

public sealed class DiagramsRelatedLinkContributor : IRelatedLinkContributor, IDisposable
{
  public const string GroupName = "Diagrams";

  private static readonly StringComparer RootStringComparer = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;

  private readonly DiagramWorkspace DiagramWorkspace;
  private readonly TimeWarp.DevTools.RepoExplorer.RepositoryExplorer RepositoryExplorer;

  public DiagramsRelatedLinkContributor(DiagramWorkspace diagramWorkspace, TimeWarp.DevTools.RepoExplorer.RepositoryExplorer repositoryExplorer)
  {
    DiagramWorkspace = diagramWorkspace ?? throw new ArgumentNullException(nameof(diagramWorkspace));
    RepositoryExplorer = repositoryExplorer ?? throw new ArgumentNullException(nameof(repositoryExplorer));
    DiagramWorkspace.CatalogChanged += OnCatalogChanged;
  }

  public event Action? LinksChanged;

  public string Group => GroupName;

  public async Task<IReadOnlyList<RelatedLink>> GetLinksAsync(RelatedLinkRequest relatedLinkRequest, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(relatedLinkRequest);
    Task<DiagramCatalogResult> latest = DiagramWorkspace.LatestAsync(DiagramWorkspace.GetAsync());
    if (!latest.IsCompleted)
    {
      _ = latest.ContinueWith(_ => LinksChanged?.Invoke(), CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
    }

    DiagramCatalogResult diagramCatalogResult = await latest.WaitAsync(cancellationToken).ConfigureAwait(false);
    if (diagramCatalogResult.DiagramCatalog is not DiagramCatalog diagramCatalog)
    {
      return diagramCatalogResult.RepositoryRoot is string failedRoot && SameRoot(relatedLinkRequest.RepositoryRoot, failedRoot)
        ? throw new InvalidOperationException(diagramCatalogResult.Message ?? $"Diagrams could not load {failedRoot}.")
        : [];
    }

    if (!SameRoot(relatedLinkRequest.RepositoryRoot, diagramCatalog.RepositoryRoot))
    {
      return [];
    }

    return relatedLinkRequest switch
    {
      RelatedLinkRequest.FoldersRequest foldersRequest => DiagramRelatedLinks.ForFolders(diagramCatalog, foldersRequest.Folders),
      RelatedLinkRequest.TypeRequest typeRequest => await GetTypeLinksAsync(diagramCatalog, typeRequest, cancellationToken).ConfigureAwait(false)
    };
  }

  private async Task<IReadOnlyList<RelatedLink>> GetTypeLinksAsync
  (
    DiagramCatalog diagramCatalog,
    RelatedLinkRequest.TypeRequest typeRequest,
    CancellationToken cancellationToken
  )
  {
    RepositoryExplorerResult repositoryExplorerResult = await RepositoryExplorer.LatestAsync(RepositoryExplorer.GetAsync()).WaitAsync(cancellationToken).ConfigureAwait(false);
    RepositoryMap? repositoryMap = repositoryExplorerResult.RepositoryMap;
    return repositoryMap is not null && DiagramTypeLink.IsSameRepository(repositoryMap, diagramCatalog)
      ? DiagramRelatedLinks.ForType(repositoryMap, diagramCatalog, typeRequest.TypeFullName, typeRequest.DeclaringFile)
      : [];
  }

  public void Dispose() => DiagramWorkspace.CatalogChanged -= OnCatalogChanged;

  private void OnCatalogChanged(DiagramCatalogResult diagramCatalogResult) => LinksChanged?.Invoke();

  private static bool SameRoot(string left, string right) =>
    RootStringComparer.Equals(Path.TrimEndingDirectorySeparator(left), Path.TrimEndingDirectorySeparator(right));
}
