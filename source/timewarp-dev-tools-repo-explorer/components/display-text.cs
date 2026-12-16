#region Purpose
// How the Repo Explorer page prints counts and times.
#endregion

#region Design
// Invariant culture with group separators, so the server renders the same text in any host culture.
// Shared by the page and its detail pane, which are separate components.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Components;

internal static class DisplayText
{
  public static string Count(int count, string one, string many) =>
    Number(count) + " " + (count == 1 ? one : many);

  public static string Number(int count) => count.ToString("N0", CultureInfo.InvariantCulture);

  public static string Milliseconds(TimeSpan timeSpan) =>
    timeSpan.TotalMilliseconds.ToString("N0", CultureInfo.InvariantCulture) + " ms";

  public static string Tier(SliceTier sliceTier) => sliceTier.ToString().ToLowerInvariant();
}
