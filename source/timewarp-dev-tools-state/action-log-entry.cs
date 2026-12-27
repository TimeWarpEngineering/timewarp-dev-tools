#region Purpose
// One row in the DevTools action log.
#endregion

#region Design
// Immutable value copied from a span ingest item. It is not an IState. The list lives on
// InspectorLog, not on InspectorState, because the HTTP ingest scope and the Blazor circuit
// do not share a scoped store. StoreId is the emitting store's Guid. RenderKind is prerender or
// interactive when the host knew; Unknown leaves the badge as an id prefix. Runtime is server or
// wasm when the exporter stamped it, so those two interactive stores stay distinct.

// Latest snapshot or diff JSON, when the span carried one.
// True when the snapshot event set snapshot.truncated.
// Value of timewarp.state.store. Empty when the span had no store tag.
#endregion

namespace TimeWarp.DevTools.State;

public sealed record ActionLogEntry
{
  public required long Sequence { get; init; }

  public required string Name { get; init; }

  public required string ActionName { get; init; }

  public required string StateTypeName { get; init; }

  public required string Status { get; init; }

  public required double DurationMilliseconds { get; init; }

  public required DateTime StartTimeUtc { get; init; }

  public string SpanId { get; init; } = "";

  public FoldedState? PreviousFoldedState { get; init; }

  public string? SnapshotJson { get; init; }

  public bool SnapshotTruncated { get; init; }

  public string Kind { get; init; } = "";

  public string StoreId { get; init; } = "";

  public RenderKind RenderKind { get; init; }

  public string Runtime { get; init; } = "";

  public IReadOnlyDictionary<string, string> Attributes { get; init; } =
    ImmutableDictionary<string, string>.Empty;
}
