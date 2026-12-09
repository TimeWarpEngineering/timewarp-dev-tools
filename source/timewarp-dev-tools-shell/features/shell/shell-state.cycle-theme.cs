#region Purpose
// Advances the theme: system, dark, light, then system again, and applies it through FluentUI.
#endregion

#region Design
// The theme switch dispatches this with no argument, so the order lives here and not in markup.
// IThemeService stores the mode and sets body[data-theme]; the shell's theme script reads the
// stored mode on the next first paint.
#endregion

namespace TimeWarp.DevTools.Shell.Features.Shell;

partial class ShellState
{
  public static class CycleThemeActionSet
  {
    public sealed class Action : IAction;

    public sealed class Handler(IStore store, IThemeService themeService) : StateActionHandler<Action>(store)
    {
      private ShellState ShellState => Store.GetState<ShellState>();

      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        ThemeMode nextThemeMode = NextTheme(ShellState.ActiveThemeMode);
        ShellState.ActiveThemeMode = nextThemeMode;
        await themeService.SetThemeAsync(nextThemeMode);
      }
    }
  }
}
