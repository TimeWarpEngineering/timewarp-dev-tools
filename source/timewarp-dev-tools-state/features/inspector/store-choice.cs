#region Purpose
// Follow the live store, pin the untagged bucket, or pin a named store.
#endregion

#region Design
// Only the picker uses marker strings. The log uses null for follow and empty for untagged.
// The default value follows live, including when the browser supplies no option.
#endregion

namespace TimeWarp.DevTools.State.Features.Inspector;

public readonly record struct StoreChoice
{
  private StoreChoice(string storeId) => PinnedStoreId = storeId;

  public string? PinnedStoreId { get; }

  public static StoreChoice Follow() => default;

  public static StoreChoice Untagged() => new("");

  public static StoreChoice Pin(string storeId)
  {
    ArgumentNullException.ThrowIfNull(storeId);
    return storeId.Length == 0 ? Untagged() : new(storeId);
  }

  public const string FollowValue = "follow:";
  public const string UntaggedValue = "untagged:";

  public static StoreChoice FromOption(string? value) => value switch
  {
    null or "" or FollowValue => Follow(),
    UntaggedValue => Untagged(),
    _ => Pin(value)
  };
}
