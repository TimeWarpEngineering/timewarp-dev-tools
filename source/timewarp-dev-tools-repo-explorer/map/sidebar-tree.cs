#region Purpose
// The Repo Explorer sidebar as one flat list of the rows on screen: the Routes group's areas and
// routes, then the Projects group's projects, slices and types, each open node followed by its
// children. It answers what the tree's keys do (the next, previous, parent, first child, first and
// last row) and whether the list is long enough to virtualize.
#endregion

#region Design
// Task 023. Pure: built each render from RouteTreeView, RepositoryTreeView and the open test the
// page reads from RepoExplorerState (IsOpen), so it follows the filter, Hide tests and every fold.
// One flat list is what <Virtualize> renders, and it keeps the Routes and Projects groups in one
// scroll and one keyboard order. Group headers and the "no route matches" line are rows too, so
// they scroll with the tree, but they are not focusable and the keys step over them.
// Keys follow the WAI-ARIA tree pattern: Down and Up move to the next or previous focusable row;
// Right opens a closed row, or moves to the first child of an open one; Left closes an open row, or
// moves to the parent; Home and End go to the first and last focusable row. Enter is the row
// button's own click, so it is not here. Move returns the row to focus and, for a fold, the node and
// whether it should open; the page dispatches the fold (RepoExplorerState.FoldNode).
// Level, PositionInSet and SetSize are the aria-level, aria-posinset and aria-setsize a virtualized
// row needs, because the rows around it may not be in the DOM.
// VirtualizeThreshold: below it every row renders, as before this task; past it the rows go through
// <Virtualize>. 300 rows is several sidebar heights, where a full render starts to cost.
// TabStopKey is the row that takes Tab (roving tabindex): the active row when it is on screen, else
// the selected row, else the first. In a SidebarMove, FocusKey is the row to focus (null: the key
// does nothing) and SidebarFold a node to open or close. A row's Index is its place in Rows, what
// the browser scrolls to while Virtualize has not drawn it; Open is null for a row that does not fold.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Map;

public sealed record SidebarTree(ImmutableArray<SidebarRow> Rows)
{
  public const int VirtualizeThreshold = 300;

  public const string RoutesGroupKey = "group:routes";

  public const string ProjectsGroupKey = "group:projects";

  public const string NoRouteMatchesKey = "empty:routes";

  public bool Virtualized => Rows.Length > VirtualizeThreshold;

  public int FocusableCount => Rows.Count(sidebarRow => sidebarRow.Focusable);

  public static SidebarTree Of(RouteTreeView routeTreeView, RepositoryTreeView repositoryTreeView, Func<string, bool, bool> isOpen)
  {
    ArgumentNullException.ThrowIfNull(routeTreeView);
    ArgumentNullException.ThrowIfNull(repositoryTreeView);
    ArgumentNullException.ThrowIfNull(isOpen);
    ImmutableArray<SidebarRow>.Builder rowsBuilder = ImmutableArray.CreateBuilder<SidebarRow>();
    void Add(SidebarRow sidebarRow) => rowsBuilder.Add(sidebarRow with { Index = rowsBuilder.Count });

    if (routeTreeView.TotalRouteCount > 0)
    {
      Add(new GroupRow(RoutesGroupKey));
      for (int areaIndex = 0; areaIndex < routeTreeView.Areas.Length; areaIndex++)
      {
        AreaNode areaNode = routeTreeView.Areas[areaIndex];
        bool areaOpen = isOpen(areaNode.Key, areaNode.AutoOpen);
        Add(new AreaRow(areaNode, areaOpen, areaIndex + 1, routeTreeView.Areas.Length));
        if (!areaOpen)
        {
          continue;
        }

        for (int routeIndex = 0; routeIndex < areaNode.Routes.Length; routeIndex++)
        {
          Add(new RouteRow(areaNode.Routes[routeIndex], areaNode.Key, routeIndex + 1, areaNode.Routes.Length));
        }
      }

      if (routeTreeView.Areas.IsEmpty)
      {
        Add(new EmptyRow(NoRouteMatchesKey));
      }
    }

    Add(new GroupRow(ProjectsGroupKey));
    for (int projectIndex = 0; projectIndex < repositoryTreeView.Projects.Length; projectIndex++)
    {
      ProjectNode projectNode = repositoryTreeView.Projects[projectIndex];
      bool projectOpen = isOpen(projectNode.Key, projectNode.AutoOpen);
      Add(new ProjectRow(projectNode, projectOpen, projectIndex + 1, repositoryTreeView.Projects.Length));
      if (!projectOpen)
      {
        continue;
      }

      for (int sliceIndex = 0; sliceIndex < projectNode.Slices.Length; sliceIndex++)
      {
        SliceNode sliceNode = projectNode.Slices[sliceIndex];
        bool sliceOpen = isOpen(sliceNode.Key, sliceNode.AutoOpen);
        Add(new SliceRow(sliceNode, projectNode.Key, sliceOpen, sliceIndex + 1, projectNode.Slices.Length));
        if (!sliceOpen)
        {
          continue;
        }

        for (int typeIndex = 0; typeIndex < sliceNode.Types.Length; typeIndex++)
        {
          Add(new TypeRow(sliceNode.Types[typeIndex], sliceNode.Key, typeIndex + 1, sliceNode.Types.Length));
        }
      }
    }

    return new SidebarTree(rowsBuilder.ToImmutable());
  }

  public int IndexOf(string? key)
  {
    if (key is null)
    {
      return -1;
    }

    for (int index = 0; index < Rows.Length; index++)
    {
      if (Rows[index].Key == key)
      {
        return index;
      }
    }

    return -1;
  }

  public string? TabStopKey(string? activeKey, string? selectedKey)
  {
    if (IndexOf(activeKey) is int activeIndex and >= 0 && Rows[activeIndex].Focusable)
    {
      return activeKey;
    }

    if (IndexOf(selectedKey) is int selectedIndex and >= 0 && Rows[selectedIndex].Focusable)
    {
      return selectedKey;
    }

    return FirstFocusable(0, 1);
  }

  public SidebarMove Move(string? fromKey, string key)
  {
    int index = IndexOf(fromKey);
    if (index < 0 || !Rows[index].Focusable)
    {
      return key is "ArrowDown" or "ArrowUp" or "Home" or "End" ? new SidebarMove(FirstFocusable(0, 1), null) : new SidebarMove(null, null);
    }

    SidebarRow sidebarRow = Rows[index];
    switch (key)
    {
      case "ArrowDown":
        return new SidebarMove(FirstFocusable(index + 1, 1) ?? sidebarRow.Key, null);
      case "ArrowUp":
        return new SidebarMove(FirstFocusable(index - 1, -1) ?? sidebarRow.Key, null);
      case "Home":
        return new SidebarMove(FirstFocusable(0, 1), null);
      case "End":
        return new SidebarMove(FirstFocusable(Rows.Length - 1, -1), null);
      case "ArrowRight" when sidebarRow.Open == false:
        return new SidebarMove(sidebarRow.Key, new SidebarFold(sidebarRow.Key, true, sidebarRow.AutoOpen));
      case "ArrowRight" when sidebarRow.Open == true:
        return new SidebarMove(index + 1 < Rows.Length && Rows[index + 1].ParentKey == sidebarRow.Key ? Rows[index + 1].Key : sidebarRow.Key, null);
      case "ArrowLeft" when sidebarRow.Open == true:
        return new SidebarMove(sidebarRow.Key, new SidebarFold(sidebarRow.Key, false, sidebarRow.AutoOpen));
      case "ArrowLeft" when sidebarRow.ParentKey is not null:
        return new SidebarMove(sidebarRow.ParentKey, null);
      default:
        return new SidebarMove(null, null);
    }
  }

  private string? FirstFocusable(int start, int step)
  {
    for (int index = start; index >= 0 && index < Rows.Length; index += step)
    {
      if (Rows[index].Focusable)
      {
        return Rows[index].Key;
      }
    }

    return null;
  }
}

public sealed record SidebarMove(string? FocusKey, SidebarFold? SidebarFold);

public sealed record SidebarFold(string NodeKey, bool Open, bool AutoOpen);

public abstract record SidebarRow(string Key, string? ParentKey, int Level, int PositionInSet, int SetSize)
{
  public int Index { get; init; }

  public virtual bool Focusable => true;

  public virtual bool? Open => null;

  public virtual bool AutoOpen => false;
}

public sealed record GroupRow(string GroupKey) : SidebarRow(GroupKey, null, 0, 0, 0)
{
  public override bool Focusable => false;
}

public sealed record EmptyRow(string EmptyKey) : SidebarRow(EmptyKey, null, 0, 0, 0)
{
  public override bool Focusable => false;
}

public sealed record AreaRow(AreaNode AreaNode, bool IsOpen, int Position, int Count) : SidebarRow(AreaNode.Key, null, 1, Position, Count)
{
  public override bool? Open => IsOpen;

  public override bool AutoOpen => AreaNode.AutoOpen;
}

public sealed record RouteRow(RouteNode RouteNode, string AreaKey, int Position, int Count) : SidebarRow(RouteNode.Key, AreaKey, 2, Position, Count);

public sealed record ProjectRow(ProjectNode ProjectNode, bool IsOpen, int Position, int Count) : SidebarRow(ProjectNode.Key, null, 1, Position, Count)
{
  public override bool? Open => IsOpen;

  public override bool AutoOpen => ProjectNode.AutoOpen;
}

public sealed record SliceRow(SliceNode SliceNode, string ProjectKey, bool IsOpen, int Position, int Count) : SidebarRow(SliceNode.Key, ProjectKey, 2, Position, Count)
{
  public override bool? Open => IsOpen;

  public override bool AutoOpen => SliceNode.AutoOpen;
}

public sealed record TypeRow(TypeNode TypeNode, string SliceKey, int Position, int Count) : SidebarRow(TypeNode.Key, SliceKey, 3, Position, Count);
