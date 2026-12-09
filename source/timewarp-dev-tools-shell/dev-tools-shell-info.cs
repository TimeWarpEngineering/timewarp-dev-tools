#region Purpose
// Product name and version strings shown by the shell.
#endregion

#region Design
// Version is the assembly's informational version with any "+commit" build metadata removed,
// falling back to the assembly version. The same helper reads plugin assembly versions for About.
#endregion

namespace TimeWarp.DevTools.Shell;

public static class DevToolsShellInfo
{
  public const string ProductName = "TimeWarp DevTools";

  public static string ShellVersion => VersionOf(typeof(DevToolsShellInfo).Assembly);

  public static string VersionOf(Assembly assembly)
  {
    ArgumentNullException.ThrowIfNull(assembly);
    string? informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
    if (!string.IsNullOrWhiteSpace(informational))
    {
      int plus = informational.IndexOf('+', StringComparison.Ordinal);
      return plus < 0 ? informational : informational[..plus];
    }

    return assembly.GetName().Version?.ToString() ?? "0.0.0";
  }
}
