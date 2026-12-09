#region Purpose
// Reads the mode FluentUI has stored so the theme switch label matches what the page shows.
#endregion

#region Design
// A new circuit starts with ShellState.ActiveThemeMode = System while the browser may have a stored Dark or
// Light mode from an earlier visit. The shell dispatches this once, after its first interactive
// render. No stored settings leaves System.
#endregion

namespace TimeWarp.DevTools.Shell.Features.Shell;

partial class ShellState
{
  public static class SyncThemeActionSet
  {
    public sealed class Action : IAction;

    public sealed class Handler(IStore store, IThemeService themeService) : StateActionHandler<Action>(store)
    {
      private ShellState ShellState => Store.GetState<ShellState>();

      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        ThemeSettings? themeSettings = await themeService.GetThemeSettingsAsync();
        ShellState.ActiveThemeMode = themeSettings?.Mode ?? ThemeMode.System;
      }
    }
  }
}
