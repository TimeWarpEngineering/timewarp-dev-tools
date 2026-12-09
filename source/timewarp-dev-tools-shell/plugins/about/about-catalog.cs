#region Purpose
// Builds the About report: shell version and one row per registered plugin.
#endregion

#region Design
// Read builds a fresh report from the registry each call. The registry never changes after
// startup, so this is cheap and has no cache to keep in sync.
// JSON property names are camelCase from the web defaults Results.Json uses.
#endregion

namespace TimeWarp.DevTools.Shell.Plugins.About;

public sealed record AboutPluginEntry(string Id, string Name, string Assembly, string Version);

public sealed record AboutReport(string ShellVersion, IReadOnlyList<AboutPluginEntry> Plugins);

public sealed class AboutCatalog(IDevToolsPluginRegistry devToolsPluginRegistry)
{
  public AboutReport Read()
  {
    List<AboutPluginEntry> entries = [];
    foreach (DevToolsPlugin devToolsPlugin in devToolsPluginRegistry.Plugins)
    {
      Assembly assembly = devToolsPlugin.GetType().Assembly;
      entries.Add
      (
        new AboutPluginEntry
        (
          devToolsPlugin.Id,
          devToolsPlugin.DisplayName,
          assembly.GetName().Name ?? "",
          DevToolsShellInfo.VersionOf(assembly)
        )
      );
    }

    return new AboutReport(DevToolsShellInfo.ShellVersion, entries);
  }
}
