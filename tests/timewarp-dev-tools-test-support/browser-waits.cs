#region Purpose
// Share browser navigation and diagram selection checks across the standalone tests.
#endregion

#region Design
// In-page history changes do not fire a load event. Wait for the destination itself.
#endregion

namespace TimeWarp.DevTools.TestSupport;

public static class BrowserWaits
{
  public static async Task GoBackToAsync(IPage page, string path)
  {
    await page.GoBackAsync(new PageGoBackOptions { WaitUntil = WaitUntilState.Commit });
    await WaitForPathAsync(page, path);
  }

  public static async Task GoForwardToAsync(IPage page, string path)
  {
    await page.GoForwardAsync(new PageGoForwardOptions { WaitUntil = WaitUntilState.Commit });
    await WaitForPathAsync(page, path);
  }

  public static Task WaitForPathAsync(IPage page, string path) =>
    page.WaitForFunctionAsync
    (
      "path => location.pathname === path",
      path,
      new PageWaitForFunctionOptions { Timeout = 30_000 }
    );

  public static Task WaitForPathPrefixAsync(IPage page, string prefix) =>
    page.WaitForFunctionAsync
    (
      "prefix => location.pathname.startsWith(prefix)",
      prefix,
      new PageWaitForFunctionOptions { Timeout = 30_000 }
    );

  public static async Task WaitForSelectedAsync(IPage page, string name)
  {
    ILocator selectedLocator = page.Locator("[data-qa=diagrams-selected-name]");
    await Assertions.Expect(selectedLocator).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
    await Assertions.Expect(selectedLocator).ToHaveTextAsync(name, new LocatorAssertionsToHaveTextOptions { Timeout = 60_000 });
  }
}
