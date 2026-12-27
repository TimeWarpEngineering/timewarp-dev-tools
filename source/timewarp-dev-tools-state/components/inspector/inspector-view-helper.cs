#region Purpose
// Pure formatting for the Inspector page and its panels: labels, CSS classes, and tab lists.
#endregion

#region Design
// Static and stateless. Each method takes the values it formats, so the components read state and
// pass it in, and nothing here touches InspectorLog or dispatches.

// Store picker value for the current pin, or follow when the pin is not listed.
// Row classes: row, plus selected and init when they apply.
// Store badge classes, prefixed with prefix when given.
#endregion

namespace TimeWarp.DevTools.State.Components.Inspector;

public static class InspectorViewHelper
{
  public sealed record Tab<T>(T Value, string Label, string Qa) where T : struct, Enum;

  public static IReadOnlyList<Tab<DetailTab>> DetailTabs { get; } =
  [
    new(DetailTab.Action, "Action", "tab-action"),
    new(DetailTab.State, "State", "tab-state"),
    new(DetailTab.Diff, "Diff", "tab-diff"),
    new(DetailTab.Manifest, "Manifest", "tab-manifest")
  ];

  public static IReadOnlyList<Tab<JsonView>> JsonViewTabs { get; } =
  [
    new(JsonView.Tree, "Tree", "view-tree"),
    new(JsonView.Raw, "Raw", "view-raw")
  ];

  public static string TruncatedHint(StateDiff.Result result)
  {
    ArgumentNullException.ThrowIfNull(result);
    return (result.BeforeTruncated, result.AfterTruncated) switch
    {
      (true, true) => "The previous and selected snapshots are truncated.",
      (true, false) => "The previous snapshot is truncated.",
      _ => "The selected snapshot is truncated."
    };
  }

  public static string StoreSelectValue(IReadOnlyList<StoreSummary> stores, string? pinnedStoreId)
  {
    if (!StoreSelection.IsListed(stores, pinnedStoreId) || pinnedStoreId is null)
    {
      return StoreChoice.FollowValue;
    }

    return pinnedStoreId.Length == 0 ? StoreChoice.UntaggedValue : pinnedStoreId;
  }

  public static string StoreOptionValue(StoreSummary storeSummary)
  {
    ArgumentNullException.ThrowIfNull(storeSummary);
    return storeSummary.StoreId.Length == 0 ? StoreChoice.UntaggedValue : storeSummary.StoreId;
  }

  public static string StoreOptionText(StoreSummary storeSummary)
  {
    ArgumentNullException.ThrowIfNull(storeSummary);
    if (storeSummary.StoreId.Length == 0)
    {
      return "(untagged)";
    }

    string label = StoreBadge.Label(storeSummary.StoreId, storeSummary.RenderKind);
    if (label.Length == 0)
    {
      return storeSummary.StoreId;
    }

    return label + " " + storeSummary.StoreId;
  }

  public static string RowClass(ActionLogEntry actionLogEntry, long selectedSequence)
  {
    ArgumentNullException.ThrowIfNull(actionLogEntry);
    string css = "row";
    if (actionLogEntry.Sequence == selectedSequence)
    {
      css += " selected";
    }

    if (string.Equals(actionLogEntry.Kind, InspectorCapture.InitKind, StringComparison.Ordinal))
    {
      css += " init";
    }

    return css;
  }

  public static string TabClass<T>(T tab, T current) where T : struct, Enum =>
    EqualityComparer<T>.Default.Equals(tab, current) ? "tab active" : "tab";

  public static string BadgeClass(string? prefix, string label)
  {
    ArgumentNullException.ThrowIfNull(label);
    string css = label.Length == 0 ? "store-badge" : "store-badge on";
    return string.IsNullOrEmpty(prefix) ? css : prefix + " " + css;
  }

  public static string RowTime(DateTime startTimeUtc) =>
    startTimeUtc.ToLocalTime().ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture);

  public static string Duration(double milliseconds) =>
    milliseconds.ToString("0.0", CultureInfo.InvariantCulture) + " ms";
}
