#region Purpose
// Process-wide action log shared by HTTP ingest and the Blazor circuit.
#endregion

#region Design
// IStore is scoped. An ingest request and a circuit would otherwise each hold an empty log.
// Changed fires outside Sync. A render copies its inputs under Sync and filters and diffs after release.
// While paused, the first write forks the visible buffer. Both buffers share immutable rows and
// snapshots. Resume publishes the fork, including snapshots whose rows have already rolled off.
// Each store keeps its original sequence and latest snapshots until Clear or store eviction.
// MaxStores must fit every visible store. Eviction favors discarded prerender requests.
// A caller can ask about another state at this sequence. Only the row's own diff is cached.
// RecordOversizedBatch counts span posts refused with HTTP 413. It adds no row, so it raises
// Changed even while paused.
// Clear drops visible spans and the pause buffer and resets the refusal count.
// It raises Changed whenever anything was cleared, even just the count.
#endregion

namespace TimeWarp.DevTools.State;

public sealed class InspectorLog
{
  public const int MaxEntries = 500;
  public const int MaxStores = MaxEntries;

  private readonly object Sync = new();
  private LogBuffer VisibleLogBuffer = new();
  private LogBuffer? PendingLogBuffer;
  private long NextSequence = 1;
  private bool Paused;
  private long OversizedBatches;

  public event Action? Changed;

  public long OversizedBatchCount
  {
    get
    {
      lock (Sync)
      {
        return OversizedBatches;
      }
    }
  }

  internal void RecordOversizedBatch()
  {
    lock (Sync)
    {
      OversizedBatches++;
    }

    Changed?.Invoke();
  }

  public bool IsPaused
  {
    get
    {
      lock (Sync)
      {
        return Paused;
      }
    }
  }

  public IReadOnlyList<ActionLogEntry> Snapshot()
  {
    lock (Sync)
    {
      return VisibleLogBuffer.Entries.ToArray();
    }
  }

  public IReadOnlyList<StoreSummary> ListStores()
  {
    lock (Sync)
    {
      return OrderStores();
    }
  }

  public IReadOnlyList<FoldedState> FoldStore(string storeId)
  {
    ArgumentNullException.ThrowIfNull(storeId);
    lock (Sync)
    {
      return FoldStoreLocked(storeId);
    }
  }

  public IReadOnlyList<FoldedState> FoldThrough(long sequence)
  {
    lock (Sync)
    {
      ActionLogEntry? selectedActionLogEntry = Find(sequence);
      return selectedActionLogEntry is null ? [] : FoldThroughLocked(selectedActionLogEntry);
    }
  }

  private IReadOnlyList<FoldedState> FoldThroughLocked(ActionLogEntry selectedActionLogEntry)
  {
    Dictionary<string, FoldedState> folded = new(StringComparer.Ordinal);
    foreach (ActionLogEntry actionLogEntry in VisibleLogBuffer.Entries)
    {
      if (actionLogEntry.Sequence > selectedActionLogEntry.Sequence)
      {
        break;
      }

      if (string.Equals(actionLogEntry.StoreId, selectedActionLogEntry.StoreId, StringComparison.Ordinal))
      {
        Note(folded, actionLogEntry);
      }
    }

    return Order(folded.Values);
  }

  private ActionLogEntry? Find(long sequence) =>
    sequence == 0 ? null : VisibleLogBuffer.Entries.Find(actionLogEntry => actionLogEntry.Sequence == sequence);

  public bool TryGetEntry(long sequence, out ActionLogEntry? actionLogEntry)
  {
    lock (Sync)
    {
      actionLogEntry = Find(sequence);
      return actionLogEntry is not null;
    }
  }

  public bool TryGetPreviousSnapshot(string stateTypeName, long sequence, out FoldedState? foldedState)
  {
    ArgumentNullException.ThrowIfNull(stateTypeName);
    lock (Sync)
    {
      ActionLogEntry? actionLogEntry = Find(sequence);
      if (actionLogEntry is null || stateTypeName.Length == 0)
      {
        foldedState = null;
        return false;
      }

      foldedState = string.Equals(actionLogEntry.StateTypeName, stateTypeName, StringComparison.Ordinal)
        ? actionLogEntry.PreviousFoldedState
        : FoldThroughLocked(actionLogEntry).FirstOrDefault(candidateFoldedState =>
          string.Equals(candidateFoldedState.StateTypeName, stateTypeName, StringComparison.Ordinal));
      return foldedState is not null;
    }
  }

  internal sealed record RenderSnapshot
  (
    ActionLogEntry[] Entries,
    StoreSummary[] Stores,
    string StoreId,
    ActionLogEntry? SelectedActionLogEntry,
    IReadOnlyList<FoldedState> Folded,
    bool StateAfterAction,
    bool IsPaused,
    long OversizedBatchCount
  );

  internal RenderSnapshot ReadForRender(long sequence, string? pinnedStoreId)
  {
    lock (Sync)
    {
      StoreSummary[] stores = OrderStores();
      string storeId = StoreSelection.Effective(stores, pinnedStoreId);
      ActionLogEntry? selectedActionLogEntry = Find(sequence);
      bool after = selectedActionLogEntry is not null && string.Equals(selectedActionLogEntry.StoreId, storeId, StringComparison.Ordinal);
      return new RenderSnapshot
      (
        VisibleLogBuffer.Entries.ToArray(), stores, storeId, selectedActionLogEntry,
        after ? FoldThroughLocked(selectedActionLogEntry!) : FoldStoreLocked(storeId),
        after, Paused, OversizedBatches
      );
    }
  }

  public void Add(ActionLogEntry actionLogEntry)
  {
    ArgumentNullException.ThrowIfNull(actionLogEntry);
    Action? changed = null;
    lock (Sync)
    {
      LogBuffer logBuffer = Paused ? PendingLogBuffer ??= VisibleLogBuffer.Copy() : VisibleLogBuffer;
      logBuffer.Append(actionLogEntry, NextSequence++);
      if (!Paused)
      {
        changed = Changed;
      }
    }

    changed?.Invoke();
  }

  public void SetPaused(bool paused)
  {
    Action? changed = null;
    lock (Sync)
    {
      if (Paused != paused)
      {
        Paused = paused;
        changed = Changed;
      }

      if (!paused && PendingLogBuffer is not null)
      {
        VisibleLogBuffer = PendingLogBuffer;
        PendingLogBuffer = null;
      }
    }

    changed?.Invoke();
  }

  public void Clear()
  {
    Action? changed = null;
    lock (Sync)
    {
      bool hadAny = VisibleLogBuffer.Entries.Count > 0 || PendingLogBuffer is not null || OversizedBatches > 0;
      OversizedBatches = 0;
      VisibleLogBuffer = new();
      PendingLogBuffer = null;
      if (hadAny)
      {
        changed = Changed;
      }
    }

    changed?.Invoke();
  }

  private static ActionLogEntry WithSequence(ActionLogEntry actionLogEntry, long sequence, FoldedState? previousFoldedState) =>
    new()
    {
      Sequence = sequence,
      PreviousFoldedState = previousFoldedState,
      Name = actionLogEntry.Name,
      ActionName = actionLogEntry.ActionName,
      StateTypeName = actionLogEntry.StateTypeName,
      Status = actionLogEntry.Status,
      DurationMilliseconds = actionLogEntry.DurationMilliseconds,
      StartTimeUtc = actionLogEntry.StartTimeUtc,
      SpanId = actionLogEntry.SpanId,
      SnapshotJson = actionLogEntry.SnapshotJson,
      SnapshotTruncated = actionLogEntry.SnapshotTruncated,
      Kind = actionLogEntry.Kind,
      StoreId = actionLogEntry.StoreId,
      Render = actionLogEntry.Render,
      Runtime = actionLogEntry.Runtime,
      Attributes = actionLogEntry.Attributes
    };

  private IReadOnlyList<FoldedState> FoldStoreLocked(string storeId) =>
    VisibleLogBuffer.Stores.TryGetValue(storeId, out StoreWork? storeWork) ? Order(storeWork.Latest.Values) : [];

  private StoreSummary[] OrderStores() =>
    VisibleLogBuffer.Stores.Values
      .OrderByDescending(storeWork => storeWork.FirstSequence)
      .ThenBy(storeWork => storeWork.StoreId, StringComparer.Ordinal)
      .Select(storeWork => new StoreSummary
      {
        StoreId = storeWork.StoreId,
        Render = storeWork.Render
      })
      .ToArray();

  private static void Note(Dictionary<string, FoldedState> folded, ActionLogEntry actionLogEntry)
  {
    if (actionLogEntry.StateTypeName.Length == 0 || string.IsNullOrEmpty(actionLogEntry.SnapshotJson))
    {
      return;
    }

    folded[actionLogEntry.StateTypeName] = ToFolded(actionLogEntry);
  }

  private static FoldedState ToFolded(ActionLogEntry actionLogEntry) =>
    new()
    {
      StateTypeName = actionLogEntry.StateTypeName,
      Sequence = actionLogEntry.Sequence,
      Json = actionLogEntry.SnapshotJson ?? "",
      Truncated = actionLogEntry.SnapshotTruncated,
      StoreId = actionLogEntry.StoreId,
      Render = actionLogEntry.Render
    };

  private static FoldedState[] Order(IEnumerable<FoldedState> folded) =>
    folded.OrderBy(foldedState => foldedState.StateTypeName, StringComparer.Ordinal).ToArray();

  private sealed class StoreWork(string storeId, string render, long sequence)
  {
    public string StoreId { get; } = storeId;

    public string Render { get; set; } = render;

    public long FirstSequence { get; } = sequence;

    public Dictionary<string, FoldedState> Latest { get; init; } = new(StringComparer.Ordinal);
  }

  private sealed class LogBuffer
  {
    public List<ActionLogEntry> Entries { get; } = [];
    public Dictionary<string, StoreWork> Stores { get; } = new(StringComparer.Ordinal);

    public LogBuffer Copy()
    {
      LogBuffer copiedLogBuffer = new();
      copiedLogBuffer.Entries.AddRange(Entries);
      foreach (StoreWork storeWork in Stores.Values)
      {
        copiedLogBuffer.Stores.Add(storeWork.StoreId, new StoreWork(storeWork.StoreId, storeWork.Render, storeWork.FirstSequence)
        {
          Latest = new(storeWork.Latest, StringComparer.Ordinal)
        });
      }

      return copiedLogBuffer;
    }

    public void Append(ActionLogEntry actionLogEntry, long sequence)
    {
      if (!Stores.TryGetValue(actionLogEntry.StoreId, out StoreWork? storeWork))
      {
        storeWork = new StoreWork(actionLogEntry.StoreId, actionLogEntry.Render, sequence);
        Stores.Add(actionLogEntry.StoreId, storeWork);
      }
      else if (actionLogEntry.Render.Length > 0)
      {
        storeWork.Render = actionLogEntry.Render;
      }

      storeWork.Latest.TryGetValue(actionLogEntry.StateTypeName, out FoldedState? previousFoldedState);
      ActionLogEntry storedActionLogEntry = WithSequence(actionLogEntry, sequence, previousFoldedState);
      Entries.Add(storedActionLogEntry);
      Note(storeWork.Latest, storedActionLogEntry);
      if (Entries.Count > MaxEntries)
      {
        Entries.RemoveAt(0);
      }

      if (Stores.Count > MaxStores)
      {
        HashSet<string> visible = Entries.Select(actionLogEntry => actionLogEntry.StoreId).ToHashSet(StringComparer.Ordinal);
        StoreWork oldestStoreWork = Stores.Values
          .Where(candidateStoreWork => !visible.Contains(candidateStoreWork.StoreId))
          .OrderByDescending(candidateStoreWork => string.Equals(candidateStoreWork.Render, InspectorCapture.PrerenderRender, StringComparison.OrdinalIgnoreCase))
          .ThenBy(candidateStoreWork => candidateStoreWork.FirstSequence)
          .First();
        Stores.Remove(oldestStoreWork.StoreId);
      }
    }
  }
}
