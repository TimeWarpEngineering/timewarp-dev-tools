#region Purpose
// Stand in for the shell router in bUnit.
#endregion

#region Design
// Follow the navigation manager on the renderer dispatcher and cascade the new plugin sub-path.
#endregion

namespace TimeWarp.DevTools.TestSupport;

public abstract class RoutedPage<TPage> where TPage : IComponent
{
  private readonly TimeSpan Wait;
  private readonly DevToolsPlugin DevToolsPlugin;
  protected readonly IRenderedComponent<CascadingValue<DevToolsPluginContext>> RenderedComponent;
  private readonly NavigationManager NavigationManager;

  protected RoutedPage(BunitContext bunitContext, string subPath, DevToolsPlugin devToolsPlugin, string selector, int seconds = 30)
  {
    Wait = TimeSpan.FromSeconds(seconds);
    DevToolsPlugin = devToolsPlugin;
    NavigationManager = bunitContext.Services.GetRequiredService<NavigationManager>();
    NavigationManager.NavigateTo(Link(subPath));
    RenderedComponent = bunitContext.Render<CascadingValue<DevToolsPluginContext>>
    (
      componentParameterCollectionBuilder => componentParameterCollectionBuilder
        .Add(cascadingValue => cascadingValue.Value, new DevToolsPluginContext(DevToolsPlugin, subPath))
        .AddChildContent<TPage>()
    );
    RenderedComponent.WaitForAssertion(() => RenderedComponent.Find(selector).ShouldNotBeNull(), Wait);
  }

  public string Url => "/" + NavigationManager.ToBaseRelativePath(NavigationManager.Uri);

  public int HistoryCount => BunitNavigationManager.History.Count;

  public bool LastNavigationReplaced => BunitNavigationManager.History.First().Options.ReplaceHistoryEntry;

  private Bunit.TestDoubles.BunitNavigationManager BunitNavigationManager => (Bunit.TestDoubles.BunitNavigationManager)NavigationManager;

  public IElement Find(string selector) => RenderedComponent.Find(selector);

  public IReadOnlyList<IElement> FindAll(string selector) => RenderedComponent.FindAll(selector);

  public Task WaitForAssertionAsync(Action assertion) => RenderedComponent.WaitForAssertionAsync(assertion, Wait);

  public void WaitForAssertion(Action assertion) => RenderedComponent.WaitForAssertion(assertion, Wait);

  public Task FollowAsync() =>
    RenderedComponent.InvokeAsync
    (
      () =>
      {
        string relative = NavigationManager.ToBaseRelativePath(NavigationManager.Uri);
        string path = relative.Split('#', '?')[0];
        string subPath = path.Length > DevToolsPlugin.Id.Length ? path[(DevToolsPlugin.Id.Length + 1)..] : "";
        RenderedComponent.Render
        (
          componentParameterCollectionBuilder => componentParameterCollectionBuilder
            .Add(cascadingValue => cascadingValue.Value, new DevToolsPluginContext(DevToolsPlugin, subPath))
            .AddChildContent<TPage>()
        );
      }
    );

  public async Task NavigateAsync(string subPath)
  {
    NavigationManager.NavigateTo(Link(subPath));
    await FollowAsync();
  }

  public async Task BackAsync()
  {
    string previous = BunitNavigationManager.History.Skip(1).First().Uri;
    NavigationManager.NavigateTo(previous);
    await FollowAsync();
  }

  private string Link(string subPath) => new DevToolsPluginContext(DevToolsPlugin, subPath).Link(subPath);
}
