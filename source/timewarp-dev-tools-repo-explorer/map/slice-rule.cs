#region Purpose
// The rule that puts a type in a slice: its namespace under the project's SliceRoot.
#endregion

#region Design
// Same rule as analyzer TWA0009 (tw-slice-isolation). SliceRoot is the MSBuild property
// TimeWarpSliceRoot when the project sets it, else {RootNamespace}.Features. The slice id is the
// namespace path under SliceRoot with trailing structural segments (Pages, Components, Application)
// stripped, so Features.Admin.Roles.Application is slice Admin.Roles. The slice whose whole id is
// Applications is the platform slice; Applications.Widgets is a product slice, as in TWA0009's
// SliceOf (id == PlatformSliceId). The bare SliceRoot is substrate. A namespace outside SliceRoot
// is Outside.
// Folders do not decide a slice; only the namespace does.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Map;

public static class SliceRule
{
  public const string FeaturesSegment = "Features";

  public const string PlatformSliceId = "Applications";

  private static readonly string[] StructuralSuffixes = ["Pages", "Components", "Application"];

  public static string DefaultSliceRoot(string? rootNamespace) =>
    string.IsNullOrWhiteSpace(rootNamespace) ? FeaturesSegment : rootNamespace + "." + FeaturesSegment;

  public static (string Id, SliceTier Tier) Assign(string? typeNamespace, string sliceRoot)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(sliceRoot);
    string ns = typeNamespace ?? "";
    if (string.Equals(ns, sliceRoot, StringComparison.Ordinal))
    {
      return ("", SliceTier.Substrate);
    }

    if (!ns.StartsWith(sliceRoot + ".", StringComparison.Ordinal))
    {
      return ("", SliceTier.Outside);
    }

    List<string> segments = [.. ns[(sliceRoot.Length + 1)..].Split('.')];
    while (segments.Count > 0 && StructuralSuffixes.Contains(segments[^1], StringComparer.Ordinal))
    {
      segments.RemoveAt(segments.Count - 1);
    }

    if (segments.Count == 0)
    {
      return ("", SliceTier.Substrate);
    }

    string id = string.Join('.', segments);
    SliceTier sliceTier = string.Equals(id, PlatformSliceId, StringComparison.Ordinal) ? SliceTier.Platform : SliceTier.Product;
    return (id, sliceTier);
  }
}
