#region Purpose
// The Repo Explorer page's state: the loaded result, whether a load is running, the open folder
// listing and chooser popover, and how the sidebar tree is narrowed, opened and selected.
#endregion

#region Design
// Per circuit. Which repository the host maps is RepositoryExplorer's (a singleton), so every
// circuit and a browser reload see the same choice; this state holds what this page shows of it.
// RepositoryExplorerResult and RelatedLinkGroups are immutable snapshots. Handlers replace them
// whole, so [CloneShared] preserves their identity when a tree action leaves the pane unchanged.
// FolderListing is null while the browse control is closed. ChooserOpen is the Change repository
// popover; with no map on screen the page shows the chooser without it.
// The tree (task 019): Filter and HideTests only change what RepositoryTreeView lists. HideTests
// starts on so a large repository's test projects do not flood the tree. ExpandedNodes holds the
// projects and slices the user opened with no filter set; the tree starts collapsed at the project
// level. While a filter is set the tree opens the nodes that hold matches (AutoOpen) and
// FilterToggledNodes records the user's flips of that; a new filter text starts it empty, and
// clearing the filter shows ExpandedNodes again, untouched. SelectedNodeKey is the node whose
// summary the detail pane shows; it is a key, so it survives a reload and reads nothing when the
// node is gone. A load that maps another repository starts the tree over (Adopt).
// Adopt resolves CurrentNodeRouteMatch against a replacement map of the same repository so the
// pane stays mounted until the page reapplies the URL and opens its ancestors. SelectedNodeKey
// lives separately so the matrix can retain the selection.
// Routes (task 021): SelectedNodeKey may name a route (RoutePath.Key), and ExpandedNodes and
// FilterToggledNodes also hold the Routes group's area keys (FoldNode, FollowRoute).
// Load progress (task 024): RepositoryLoadStatus is the stage, project count and elapsed time of the
// load this page waits on, copied from RepositoryExplorer.RepositoryLoadStatus by RefreshLoadStatus.
// It lives here so a re-render during the load keeps it. StartLoading and Adopt clear it, so a new
// load never starts on the previous load's last stage and a finished or failed load shows its
// summary or message alone.
// Recent repositories (task 022): RecentRepositories is the chooser's list, copied from
// RepositoryExplorer.RecentRepositories (the singleton owns it) each time a load is adopted and each
// time the popover opens, so a repository another circuit mapped shows when this page next looks.
// Keyboard folds (task 023): SetOpen puts a node in the open or closed state it names, in
// ExpandedNodes with no filter or in FilterToggledNodes while one is set (so IsOpen reads it back);
// FoldNode and FollowRoute use it. Which row has keyboard focus is the tree component's, not state.
// MatrixFilter narrows matrix rows only. Hide tests is shared with the sidebar.
// Generated code (task 030): HideGenerated drops the generated-only types from the sidebar tree, in
// the manner of HideTests: on by default, so the tree of a repository whose generators emit
// thousands of helper types reads as it did before, per circuit, kept across reloads and
// repositories. OpenSourceDeclaration is the generated declaration whose read-only source the type
// pane shows (TypeDeclarationKey: the type's tree key and the declaration's index), or null; it
// names the type, so another type's pane never shows it, and any load that brings a map clears it.
// Related links (task 029): RelatedLinkGroups is what the registered IRelatedLinkContributors
// answered for the node RelatedLinksKey names (RelatedLinkRequest.Key); the pane shows them only
// while that is the node on screen. RelatedLinksGeneration counts LoadRelatedLinks dispatches, so an
// answer that arrives after a later dispatch is dropped.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

public sealed partial class RepoExplorerState : State<RepoExplorerState>
{
  [CloneShared]
  public RepositoryExplorerResult? RepositoryExplorerResult { get; private set; }

  public string? LastMappedRoot { get; private set; }

  public RepositoryExplorerResult? FailedRepositoryExplorerResult { get; private set; }

  public bool Loading { get; private set; }

  public RepositoryLoadStatus? RepositoryLoadStatus { get; private set; }

  public FolderListing? FolderListing { get; private set; }

  public bool ChooserOpen { get; private set; }

  public ImmutableArray<string> RecentRepositories { get; private set; } = [];

  public string Filter { get; private set; } = "";

  public bool HideTests { get; private set; } = true;

  public bool HideGenerated { get; private set; } = true;

  public string? OpenSourceDeclaration { get; private set; }

  public ImmutableHashSet<string> ExpandedNodes { get; private set; } = [];

  public ImmutableHashSet<string> FilterToggledNodes { get; private set; } = [];

  public string? SelectedNodeKey { get; private set; }

  [CloneShared]
  public NodeRouteMatch? CurrentNodeRouteMatch { get; private set; }

  public string MatrixFilter { get; private set; } = "";

  public string? RelatedLinksKey { get; private set; }

  [CloneShared]
  public ImmutableArray<RelatedLinkGroup> RelatedLinkGroups { get; private set; } = [];

  public long RelatedLinksGeneration { get; private set; }

  public bool Filtered => Filter.Trim().Length > 0;

  public override void Initialize()
  {
    RepositoryExplorerResult = null;
    FailedRepositoryExplorerResult = null;
    LastMappedRoot = null;
    Loading = false;
    RepositoryLoadStatus = null;
    FolderListing = null;
    ChooserOpen = false;
    RecentRepositories = [];
    Filter = "";
    HideTests = true;
    HideGenerated = true;
    OpenSourceDeclaration = null;
    ExpandedNodes = [];
    FilterToggledNodes = [];
    SelectedNodeKey = null;
    CurrentNodeRouteMatch = null;
    MatrixFilter = "";
    RelatedLinksKey = null;
    RelatedLinkGroups = [];
    RelatedLinksGeneration = 0;
  }

  public ImmutableArray<RelatedLinkGroup> RelatedLinkGroupsFor(RelatedLinkRequest? relatedLinkRequest) =>
    relatedLinkRequest is not null && string.Equals(relatedLinkRequest.Key, RelatedLinksKey, StringComparison.Ordinal) && !RelatedLinkGroups.IsDefault ? RelatedLinkGroups : [];

  public static string TypeDeclarationKey(TypeMap typeMap, int index) =>
    RepositoryTreeView.TypeKey(typeMap) + "#" + index.ToString(CultureInfo.InvariantCulture);

  public bool IsOpen(string key, bool autoOpen) =>
    Filtered ? autoOpen ^ FilterToggledNodes.Contains(key) : ExpandedNodes.Contains(key);

  private void SelectTreeNode(string key)
  {
    if (CurrentNodeRouteMatch?.Key == key)
    {
      return;
    }

    RepositoryMap? repositoryMap = RepositoryExplorerResult?.RepositoryMap;
    if (NodePath.Find(repositoryMap, key) is NodePath nodePath)
    {
      CurrentNodeRouteMatch = new NodeRouteMatch.Node(null, nodePath);
    }
    else if (RoutePath.Find(repositoryMap, key) is RoutePath routePath)
    {
      CurrentNodeRouteMatch = new NodeRouteMatch.Route(null, routePath);
    }
    else
    {
      return;
    }

    SelectedNodeKey = key;
  }

  private void SetOpen(string key, bool autoOpen, bool open)
  {
    if (Filtered)
    {
      FilterToggledNodes = open != autoOpen ? FilterToggledNodes.Add(key) : FilterToggledNodes.Remove(key);
    }
    else
    {
      ExpandedNodes = open ? ExpandedNodes.Add(key) : ExpandedNodes.Remove(key);
    }
  }

  private void Adopt(RepositoryExplorerResult repositoryExplorerResult, ImmutableArray<string> recentRepositories)
  {
    FailedRepositoryExplorerResult = null;
    RepositoryExplorerResult = repositoryExplorerResult;
    RecentRepositories = recentRepositories;
    Loading = false;
    RepositoryLoadStatus = null;
    if (repositoryExplorerResult.RepositoryMap is not RepositoryMap repositoryMap)
    {
      return;
    }

    ChooserOpen = false;
    FolderListing = null;
    OpenSourceDeclaration = null;
    if (RepositoryRoots.AreEqual(LastMappedRoot, repositoryMap.RepositoryRoot))
    {
      string? subPath = CurrentNodeRouteMatch switch
      {
        NodeRouteMatch.Node node => node.SubPath ?? node.NodePath.SubPath,
        NodeRouteMatch.Route route => route.SubPath ?? route.RoutePath.SubPath,
        _ => CurrentNodeRouteMatch?.SubPath,
      };
      CurrentNodeRouteMatch = subPath is null ? null : NodeRoute.Match(repositoryMap, subPath);
    }
    else
    {
      CurrentNodeRouteMatch = null;
      Filter = "";
      ExpandedNodes = [];
      FilterToggledNodes = [];
      SelectedNodeKey = null;
      MatrixFilter = "";
    }

    LastMappedRoot = repositoryMap.RepositoryRoot;
  }
}
