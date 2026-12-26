#region Purpose
// What the shell tells a plugin's root component about where it is rendered.
#endregion

#region Design
// Cascaded (not passed as a parameter) so a root component that declares no parameters still
// renders through DynamicComponent. SubPath is the part of the URL after /{plugin-id}/, without a
// leading slash, so a plugin can route its own deep links under its prefix.
// Link follows the shell's :nonfile constraint. Only a dot followed by a non-dot in the final
// path segment marks a file. Routing decodes escaped dots before applying the constraint.
#endregion

namespace TimeWarp.DevTools;

public sealed class DevToolsPluginContext(DevToolsPlugin devToolsPlugin, string subPath)
{
  public DevToolsPlugin DevToolsPlugin { get; } = devToolsPlugin ?? throw new ArgumentNullException(nameof(devToolsPlugin));

  public string SubPath { get; } = subPath ?? "";

  public string BasePath => "/" + DevToolsPlugin.Id;

  public string Link(string? relativePath)
  {
    string trimmed = (relativePath ?? "").TrimStart('/');
    int suffix = trimmed.AsSpan().IndexOfAny('?', '#');
    string path = suffix < 0 ? trimmed : trimmed[..suffix];
    path = path.Replace("%2E", ".", StringComparison.OrdinalIgnoreCase);
    ReadOnlySpan<char> lastSegment = path.AsSpan(path.LastIndexOf('/') + 1);
    if (lastSegment.TrimEnd('.').Contains('.'))
      throw new ArgumentException("The shell reserves paths ending in a file extension for static assets.", nameof(relativePath));

    return trimmed.Length == 0 ? BasePath : BasePath + "/" + trimmed;
  }
}
