#region Purpose
// Registration helper a host uses to add the State inspector plugin.
#endregion

#region Design
// The contract lives in TimeWarp.DevTools.Abstractions, so this extension does not reference the shell.
#endregion

namespace TimeWarp.DevTools.State;

public static class StatePluginBuilderExtensions
{
  public static IDevToolsBuilder AddState(this IDevToolsBuilder devToolsBuilder)
  {
    ArgumentNullException.ThrowIfNull(devToolsBuilder);
    return devToolsBuilder.AddPlugin<StatePlugin>();
  }
}
