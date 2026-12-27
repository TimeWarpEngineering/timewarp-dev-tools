#region Purpose
// Picks which store the State panel folds: the pinned store, or the default store.
#endregion

#region Design
// The default is the newest store whose render tag is not prerender. A prerender store is thrown
// away with its request, and enhanced navigation can prerender a new page into a fresh store while
// the existing circuit keeps running without a new init. Following the newest store would then
// swap the live fold for a discarded one. When every store is prerender, the newest store wins.
// A store with no render tag counts as live, because the host could not tell.
// The untagged bucket can be pinned just like a named store.
// A pin on a store that is no longer listed (trimmed or cleared) falls back to the default.
// PickerHelp is FollowLiveHelp with a lead-in, so the select tooltip and the visible hint
// cannot describe Follow live differently.

// Default and effective store for the State panel.
// What Follow live does: the newest non-prerender store, switching when a newer one appears.
// Newest store whose render is not prerender; the newest store when all are prerender;
// null when stores is empty.
// Stores newest first, as returned by InspectorLog.ListStores.
// The picker and the fold resolve a pin against the same list. An empty list folds to an empty id.
#endregion

namespace TimeWarp.DevTools.State.Features.Inspector;

public static class StoreSelection
{
  public const string FollowLiveHelp =
    "Follow live follows the newest non-prerender store and switches when a newer one appears.";

  public const string PickerHelp = "Choose a store to pin. " + FollowLiveHelp;

  public static StoreSummary? Default(IReadOnlyList<StoreSummary> stores)
  {
    ArgumentNullException.ThrowIfNull(stores);
    foreach (StoreSummary storeSummary in stores)
    {
      if (storeSummary.RenderKind != RenderKind.Prerender)
      {
        return storeSummary;
      }
    }

    return stores.Count == 0 ? null : stores[0];
  }

  public static string Effective(IReadOnlyList<StoreSummary> stores, StoreChoice storeChoice) =>
    (ListedPin(stores, storeChoice) ?? Default(stores))?.StoreId ?? "";

  internal static StoreSummary? ListedPin(IReadOnlyList<StoreSummary> stores, StoreChoice storeChoice)
  {
    ArgumentNullException.ThrowIfNull(stores);
    if (storeChoice == StoreChoice.Follow())
    {
      return null;
    }

    foreach (StoreSummary storeSummary in stores)
    {
      if (StoreChoice.Pin(storeSummary.StoreId) == storeChoice)
      {
        return storeSummary;
      }
    }

    return null;
  }

  public static RenderKind RenderOf(IReadOnlyList<StoreSummary> stores, string storeId)
  {
    ArgumentNullException.ThrowIfNull(stores);
    foreach (StoreSummary storeSummary in stores)
    {
      if (string.Equals(storeSummary.StoreId, storeId, StringComparison.Ordinal))
      {
        return storeSummary.RenderKind;
      }
    }

    return RenderKind.Unknown;
  }
}
