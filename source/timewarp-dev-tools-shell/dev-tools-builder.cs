#region Purpose
// Collects plugins at build time and validates them.
#endregion

#region Design
// AddPlugin validates and calls ConfigureServices at once, while the service collection is open.
// Build freezes the list into the registry. Duplicate ids are an error, not a silent replace.
#endregion

namespace TimeWarp.DevTools.Shell;

internal sealed class DevToolsBuilder(IServiceCollection serviceCollection) : IDevToolsBuilder
{
  private readonly List<DevToolsPlugin> Plugins = [];

  public IServiceCollection ServiceCollection { get; } = serviceCollection;

  public IDevToolsBuilder AddPlugin(DevToolsPlugin devToolsPlugin)
  {
    ArgumentNullException.ThrowIfNull(devToolsPlugin);
    Validate(devToolsPlugin);
    if (Plugins.Any(existingDevToolsPlugin => string.Equals(existingDevToolsPlugin.Id, devToolsPlugin.Id, StringComparison.Ordinal)))
    {
      throw new InvalidOperationException($"A DevTools plugin with id '{devToolsPlugin.Id}' is already registered.");
    }

    Plugins.Add(devToolsPlugin);
    devToolsPlugin.ConfigureServices(ServiceCollection);
    return this;
  }

  public DevToolsPluginRegistry Build() => new(Plugins);

  private static void Validate(DevToolsPlugin devToolsPlugin)
  {
    if (!DevToolsPluginId.IsValid(devToolsPlugin.Id))
    {
      throw new ArgumentException
      (
        $"DevTools plugin id '{devToolsPlugin.Id}' from {devToolsPlugin.GetType().FullName} is not kebab-case ({DevToolsPluginId.Pattern}).",
        nameof(devToolsPlugin)
      );
    }

    if (string.IsNullOrWhiteSpace(devToolsPlugin.DisplayName))
    {
      throw new ArgumentException($"DevTools plugin '{devToolsPlugin.Id}' has no display name.", nameof(devToolsPlugin));
    }

    string icon = devToolsPlugin.Icon;
    try
    {
      _ = PluginIcon.Resolve(icon);
    }
    catch (ArgumentException argumentException)
    {
      throw new ArgumentException
      (
        $"DevTools plugin '{devToolsPlugin.Id}' has unknown icon '{icon}' (FluentUI Regular, size 20).",
        nameof(devToolsPlugin),
        argumentException
      );
    }

    if (devToolsPlugin.RootComponentType is null || !typeof(IComponent).IsAssignableFrom(devToolsPlugin.RootComponentType))
    {
      throw new ArgumentException
      (
        $"DevTools plugin '{devToolsPlugin.Id}' root component {devToolsPlugin.RootComponentType?.FullName ?? "(null)"} does not implement IComponent.",
        nameof(devToolsPlugin)
      );
    }
  }
}
