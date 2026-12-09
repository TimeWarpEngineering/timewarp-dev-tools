#region Purpose
// The shell's own UI state: the theme mode chosen with the theme switch.
#endregion

#region Design
// TimeWarp.State store owned by the shell. It is not part of the plugin contract and is separate
// from any plugin's state. Theme is the FluentUI ThemeMode: System follows the browser.
#endregion

namespace TimeWarp.DevTools.Shell.Features.Shell;

public sealed partial class ShellState : State<ShellState>
{
  public ThemeMode ActiveThemeMode { get; private set; } = ThemeMode.System;

  public override void Initialize() => ActiveThemeMode = ThemeMode.System;

  public static ThemeMode NextTheme(ThemeMode themeMode) =>
    themeMode switch
    {
      ThemeMode.System => ThemeMode.Dark,
      ThemeMode.Dark => ThemeMode.Light,
      _ => ThemeMode.System
    };

  public static string ThemeLabel(ThemeMode themeMode) =>
    themeMode switch
    {
      ThemeMode.Dark => "Dark",
      ThemeMode.Light => "Light",
      _ => "System"
    };
}
