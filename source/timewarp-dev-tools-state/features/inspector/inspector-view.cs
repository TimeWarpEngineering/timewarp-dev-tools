#region Purpose
// What the Inspector page shows for one render: rows, selection, store, fold, and diff.
#endregion

#region Design
// A read-only query over InspectorLog and InspectorState, built once per render so the page and
// its panels read one consistent snapshot. Nothing here dispatches or writes. The fold follows the
// selected row when that row belongs to the shown store, otherwise the store's latest fold.
// Only the Diff tab compares snapshots for the selected row.

// Selected row, or null when nothing is selected or the row is gone.
// True when the fold stops at the selected row.
// States whose type name contains filter. When the filter matches the shown
// store's badge, every state is kept.
#endregion

namespace TimeWarp.DevTools.State.Features.Inspector;

public sealed class InspectorView
{
  public required IReadOnlyList<ActionLogEntry> Entries { get; init; }

  public ActionLogEntry? SelectedActionLogEntry { get; init; }

  [TypeStemIdentifier("Pairs with SelectedActionLogEntry; ActionDiffSelectedDiff would only repeat the type.")]
  public ActionDiff? SelectedDiff { get; init; }

  public required IReadOnlyList<StoreSummary> Stores { get; init; }

  public required string StoreId { get; init; }

  public required IReadOnlyList<FoldedState> Folded { get; init; }

  public required IReadOnlyList<FoldedState> States { get; init; }

  public bool IsPaused { get; init; }

  public long OversizedBatchCount { get; init; }

  public bool StateAfterAction { get; init; }

  public sealed record ActionDiff(ActionLogEntry ActionLogEntry, StateDiff.Result Result);

  public static InspectorView Create(InspectorLog inspectorLog, InspectorState inspectorState)
  {
    ArgumentNullException.ThrowIfNull(inspectorLog);
    ArgumentNullException.ThrowIfNull(inspectorState);

    string filter = inspectorState.Filter.Trim();
    InspectorLog.RenderSnapshot renderSnapshot = inspectorLog.ReadForRender(inspectorState.SelectedSequence, inspectorState.SelectedStoreChoice);
    ActionLogEntry? selectedActionLogEntry = renderSnapshot.SelectedActionLogEntry;
    return new InspectorView
    {
      Entries = FilterEntries(renderSnapshot.Entries, filter),
      SelectedActionLogEntry = selectedActionLogEntry,
      SelectedDiff = inspectorState.DetailTab == InspectorState.DetailTabDiff && selectedActionLogEntry is not null
        ? new ActionDiff(selectedActionLogEntry, DiffFor(selectedActionLogEntry))
        : null,
      Stores = renderSnapshot.Stores,
      StoreId = renderSnapshot.StoreId,
      Folded = renderSnapshot.Folded,
      States = FilterStates(renderSnapshot.Folded, renderSnapshot.Stores, renderSnapshot.StoreId, filter),
      StateAfterAction = renderSnapshot.StateAfterAction,
      IsPaused = renderSnapshot.IsPaused,
      OversizedBatchCount = renderSnapshot.OversizedBatchCount
    };
  }

  public static IReadOnlyList<ActionLogEntry> FilterEntries(IReadOnlyList<ActionLogEntry> entries, string filter)
  {
    ArgumentNullException.ThrowIfNull(entries);
    if (string.IsNullOrEmpty(filter))
    {
      return entries;
    }

    return entries
      .Where(actionLogEntry =>
        actionLogEntry.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)
        || actionLogEntry.ActionName.Contains(filter, StringComparison.OrdinalIgnoreCase)
        || actionLogEntry.StateTypeName.Contains(filter, StringComparison.OrdinalIgnoreCase)
        || StoreBadge.Matches(actionLogEntry.StoreId, actionLogEntry.RenderKind, filter, actionLogEntry.Runtime))
      .ToArray();
  }

  public static IReadOnlyList<FoldedState> FilterStates
  (
    IReadOnlyList<FoldedState> folded,
    IReadOnlyList<StoreSummary> stores,
    string storeId,
    string filter
  )
  {
    ArgumentNullException.ThrowIfNull(folded);
    if (string.IsNullOrEmpty(filter) || StoreBadge.Matches(storeId, StoreSelection.RenderOf(stores, storeId), filter))
    {
      return folded;
    }

    return folded
      .Where(foldedState => foldedState.StateTypeName.Contains(filter, StringComparison.OrdinalIgnoreCase))
      .ToArray();
  }

  private static StateDiff.Result DiffFor(ActionLogEntry actionLogEntry)
  {
    string rootName = actionLogEntry.StateTypeName.Length == 0 ? actionLogEntry.Name : actionLogEntry.StateTypeName;
    FoldedState? foldedState = actionLogEntry.PreviousFoldedState;
    return StateDiff.Compare
    (
      foldedState?.Json,
      foldedState?.Truncated ?? false,
      actionLogEntry.SnapshotJson,
      actionLogEntry.SnapshotTruncated,
      rootName.Length == 0 ? "state" : rootName
    );
  }
}
