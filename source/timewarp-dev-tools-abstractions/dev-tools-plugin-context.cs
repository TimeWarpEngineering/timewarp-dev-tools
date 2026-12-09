#region Purpose
// What the shell tells a plugin's root component about where it is rendered.
#endregion

#region Design
// Cascaded (not passed as a parameter) so a root component that declares no parameters still
// renders through DynamicComponent. SubPath is the part of the URL after /{plugin-id}/, without a
// leading slash, so a plugin can route its own deep links under its prefix.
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
    return trimmed.Length == 0 ? BasePath : BasePath + "/" + trimmed;
  }
}
