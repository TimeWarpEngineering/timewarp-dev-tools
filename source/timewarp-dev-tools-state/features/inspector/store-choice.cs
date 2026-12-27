#region Purpose
// Follow the live store, pin the untagged bucket, or pin a named store.
#endregion

#region Design
// Only the picker uses marker strings. Store ids are Guids, so neither marker collides with a real id.
// The default value follows live, including when the browser supplies no option.
#endregion

namespace TimeWarp.DevTools.State.Features.Inspector;

public readonly record struct StoreChoice
{
  private enum ChoiceKind { Follow, Untagged, Named }

  private StoreChoice(ChoiceKind choiceKind, string? storeId = null)
  {
    SelectedChoiceKind = choiceKind;
    StoreId = storeId;
  }

  private ChoiceKind SelectedChoiceKind { get; }
  private string? StoreId { get; }

  public static StoreChoice Follow() => default;

  public static StoreChoice Untagged() => new(ChoiceKind.Untagged);

  public static StoreChoice Pin(string storeId)
  {
    ArgumentNullException.ThrowIfNull(storeId);
    return storeId.Length == 0 ? Untagged() : new(ChoiceKind.Named, storeId);
  }

  private const string FollowValue = "follow:";
  private const string UntaggedValue = "untagged:";

  public string ToOption() => SelectedChoiceKind switch
  {
    ChoiceKind.Follow => FollowValue,
    ChoiceKind.Untagged => UntaggedValue,
    ChoiceKind.Named => StoreId!,
    _ => throw new InvalidOperationException()
  };

  public static StoreChoice FromOption(string? value) => value switch
  {
    null or "" or FollowValue => Follow(),
    UntaggedValue => Untagged(),
    _ => Pin(value)
  };
}
