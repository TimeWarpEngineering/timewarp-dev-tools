#region Purpose
// The Diagrams page's state: the catalog it shows, the selected diagram, the source pane toggle,
// whether a load is running, and the open folder listing.
#endregion

#region Design
// Per circuit. Which repository the host draws is DiagramWorkspace's (a singleton), so every circuit
// and a browser reload see the same choice; this state holds what this page shows of it.
// SelectedId survives a live reload because entry ids are stable. Adopt picks a selection when the
// current one is gone: the first Ramani model, else the observed package diagram.
// FolderListing is null while the browse control is closed.
#endregion

namespace TimeWarp.DevTools.Diagrams.Features.Diagrams;

public sealed partial class DiagramsState : State<DiagramsState>
{
  public DiagramCatalogResult? DiagramCatalogResult { get; private set; }

  public bool Loading { get; private set; }

  public FolderListing? FolderListing { get; private set; }

  public string? SelectedId { get; private set; }

  public bool ShowSource { get; private set; }

  public DiagramEntry? SelectedDiagramEntry => DiagramCatalogResult?.DiagramCatalog?.Find(SelectedId);

  public override void Initialize()
  {
    DiagramCatalogResult = null;
    Loading = false;
    FolderListing = null;
    SelectedId = null;
    ShowSource = false;
  }

  private void Adopt(DiagramCatalogResult diagramCatalogResult)
  {
    DiagramCatalogResult = diagramCatalogResult;
    DiagramCatalog? diagramCatalog = diagramCatalogResult.DiagramCatalog;
    if (diagramCatalog is null || diagramCatalog.Find(SelectedId) is not null)
    {
      return;
    }

    SelectedId = (diagramCatalog.Groups().SelectMany(group => group).FirstOrDefault(diagramEntry => DiagramKinds.IsRamani(diagramEntry.DiagramKind))
      ?? diagramCatalog.Entries.FirstOrDefault())?.Id;
  }
}
