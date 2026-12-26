#region Purpose
// The Diagrams page's state: the catalog it shows, the selected diagram, the source pane toggle,
// whether a load is running, the open folder listing, and how the sidebar list is narrowed and laid
// out (filter, hidden test models, collapsed kind groups, hidden list).
#endregion

#region Design
// Per circuit. Which repository the host draws is DiagramWorkspace's (a singleton), so every circuit
// and a browser reload see the same choice; this state holds what this page shows of it.
// DiagramCatalogResult and CollapsedKinds are immutable snapshots. Handlers replace them on
// a load or a fold, so [CloneShared] lets page actions reuse both without copying their entries.
// Entry ids can be reused on live reload. Adopt picks a selection when the
// current one is gone: the first model outside test code, else the first model, else the first
// solution diagram (DiagramEntry.IsSolutionDiagram).
// FolderListing is null while the browse control is closed.
// Filter, HideTestModels and CollapsedKinds only change what the sidebar lists (DiagramListView);
// they never change the selection. HideTestModels starts on so test models do not flood a large
// repository's list. ListHidden collapses the whole sidebar.
// Deep links (task 028): RouteSubPath is the plugin sub-path last followed (null before the first
// FollowRoute), RouteMessage the not-found note for it, SelectedElement the drawn element it names.
// Adopt matches the open link first because another model can take the old id. Only when the link
// no longer names a diagram does Adopt follow the retained id and match the element again.
// The empty sub-path is the default selection Adopt picks.
// Following the empty sub-path keeps a selection that is still in the catalog when the route before
// it was empty too (null on a cold load): the first FollowRoute of a cold load of /diagrams runs after
// the catalog is on screen, and a sidebar click can land before it (CI run 50584378522). Coming back
// to the empty sub-path from a named diagram (Back, a bare URL) still shows the default diagram.
// RepositoryMap is the Repo Explorer's map, set only when the host registers the Repo Explorer
// (LoadTypeMap); the page offers type links only while it maps the repository the catalog draws.
// The map is immutable records the Repo Explorer shares between circuits, so the state's clone copies
// it by reference ([CloneShared]); the generator cannot see its fields through the reference assembly.
#endregion

namespace TimeWarp.DevTools.Diagrams.Features.Diagrams;

public sealed partial class DiagramsState : State<DiagramsState>
{
  [CloneShared]
  public DiagramCatalogResult? DiagramCatalogResult { get; private set; }

  public string? LastDrawnRoot { get; private set; }

  public DiagramCatalogResult? FailedDiagramCatalogResult { get; private set; }

  public bool Loading { get; private set; }

  public FolderListing? FolderListing { get; private set; }

  public string? SelectedId { get; private set; }

  public bool ShowSource { get; private set; }

  public string Filter { get; private set; } = "";

  public bool HideTestModels { get; private set; } = true;

  [CloneShared]
  public ImmutableHashSet<DiagramKind> CollapsedKinds { get; private set; } = [];

  public bool ListHidden { get; private set; }

  public string? RouteSubPath { get; private set; }

  public string? RouteMessage { get; private set; }

  public string? SelectedElement { get; private set; }

  [CloneShared]
  public RepositoryMap? RepositoryMap { get; private set; }

  public DiagramEntry? SelectedDiagramEntry => DiagramCatalogResult?.DiagramCatalog?.Find(SelectedId);

  public override void Initialize()
  {
    DiagramCatalogResult = null;
    LastDrawnRoot = null;
    FailedDiagramCatalogResult = null;
    Loading = false;
    FolderListing = null;
    SelectedId = null;
    ShowSource = false;
    Filter = "";
    HideTestModels = true;
    CollapsedKinds = [];
    ListHidden = false;
    RouteSubPath = null;
    RouteMessage = null;
    SelectedElement = null;
    RepositoryMap = null;
  }

  private void ClearSelection()
  {
    RouteSubPath = "";
    SelectedId = null;
    RouteMessage = null;
    SelectedElement = null;
  }

  private void Adopt(DiagramCatalogResult diagramCatalogResult)
  {
    FailedDiagramCatalogResult = null;
    DiagramCatalogResult = diagramCatalogResult;
    DiagramCatalog? diagramCatalog = diagramCatalogResult.DiagramCatalog;
    if (diagramCatalog is null)
    {
      return;
    }

    if (LastDrawnRoot is not null && !RepositoryRoots.AreEqual(LastDrawnRoot, diagramCatalog.RepositoryRoot))
    {
      ClearSelection();
    }

    LastDrawnRoot = diagramCatalog.RepositoryRoot;
    if (!string.IsNullOrEmpty(RouteSubPath))
    {
      DiagramRouteMatch diagramRouteMatch = DiagramRoute.Match(diagramCatalog, RouteSubPath);
      if (diagramRouteMatch.DiagramEntry is null && diagramCatalog.Find(SelectedId) is DiagramEntry currentDiagramEntry)
      {
        string[] segments = RouteSubPath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        string subPath = DiagramRoute.SubPath(currentDiagramEntry);
        if (segments.Length == 4)
        {
          subPath += "/" + DiagramRoute.ElementsSegment + "/" + segments[3];
        }

        diagramRouteMatch = DiagramRoute.Match(diagramCatalog, subPath);
      }

      ApplyRoute(diagramCatalog, diagramRouteMatch);
      return;
    }

    if (diagramCatalog.Find(SelectedId) is null)
    {
      SelectedId = DefaultId(diagramCatalog);
    }
  }

  private void ApplyRoute(DiagramCatalog diagramCatalog, DiagramRouteMatch diagramRouteMatch)
  {
    bool keepsSelection = diagramRouteMatch.IsDefault && string.IsNullOrEmpty(RouteSubPath) && diagramCatalog.Find(SelectedId) is not null;
    RouteSubPath = diagramRouteMatch.SubPath;
    RouteMessage = diagramRouteMatch.Message;
    SelectedElement = diagramRouteMatch.ElementName;
    if (!keepsSelection)
    {
      SelectedId = diagramRouteMatch.IsDefault ? DefaultId(diagramCatalog) : diagramRouteMatch.DiagramEntry?.Id;
    }
  }

  private static string? DefaultId(DiagramCatalog diagramCatalog)
  {
    DiagramEntry[] modelDiagramEntries = [.. diagramCatalog.Groups().SelectMany(grouping => grouping).Where(diagramEntry => !diagramEntry.IsSolutionDiagram)];
    return (modelDiagramEntries.FirstOrDefault(diagramEntry => !diagramEntry.IsTestModel)
      ?? modelDiagramEntries.FirstOrDefault()
      ?? diagramCatalog.Groups().SelectMany(grouping => grouping).FirstOrDefault())?.Id;
  }
}
