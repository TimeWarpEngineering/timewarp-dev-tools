#region Purpose
// The TWA0009 tier a namespace falls in, relative to its project's SliceRoot.
#endregion

#region Design
// Mirrors tw-slice-isolation: Product and Platform (Applications) slices, the bare SliceRoot
// (Substrate), and everything else (Outside). Declaration order is the page's display order.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Map;

public enum SliceTier
{
  Product,
  Platform,
  Substrate,
  Outside,
}
