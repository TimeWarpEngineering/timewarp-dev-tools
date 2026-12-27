#region Purpose
// One store in the inspector's store menu.
#endregion

#region Design
// Menu order is the sequence of each store's first span, newest first. RenderKind is the
// host label when the span carried one.
// StoreId empty is the single bucket for spans that predate the store tag.

// Value of timewarp.state.store. Empty when the span had no store tag.
#endregion

namespace TimeWarp.DevTools.State.Features.Inspector;

public sealed class StoreSummary
{
  public required string StoreId { get; init; }

  public RenderKind RenderKind { get; init; }
}
