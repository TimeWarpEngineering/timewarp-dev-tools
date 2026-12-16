#region Purpose
// A key pressed on one row of the Repo Explorer sidebar tree, as the row hands it to the tree.
#endregion

#region Design
// Task 023. RepoExplorerTreeRow raises it from its button's keydown, so RepoExplorerTree knows which
// row had focus without tracking focus events; SidebarTree.Move decides what the key does.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Components;

public sealed record SidebarRowKey(SidebarRow SidebarRow, KeyboardEventArgs KeyboardEventArgs);
