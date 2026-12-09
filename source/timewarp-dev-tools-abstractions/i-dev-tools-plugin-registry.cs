#region Purpose
// Read-only view of the registered plugins.
#endregion

#region Design
// A singleton built once from the builder. Order is registration order, external plugins first,
// then the shell's built-in About plugin. The first plugin is the one "/" opens.
#endregion

namespace TimeWarp.DevTools;

public interface IDevToolsPluginRegistry
{
  IReadOnlyList<DevToolsPlugin> Plugins { get; }

  DevToolsPlugin DefaultDevToolsPlugin { get; }

  DevToolsPlugin? Find(string? id);
}
