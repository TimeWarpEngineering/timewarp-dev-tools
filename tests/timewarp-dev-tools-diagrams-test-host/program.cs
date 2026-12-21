#region Purpose
// Test host for the Diagrams browser tests: the standalone shell with Diagrams and fake providers.
#endregion

#region Design
// The product's standalone host no longer adds Diagrams (RFC task 017, decision 5A), so the closed-box
// browser tests start this host instead. It matches the old standalone host: the Repo Explorer, then
// Diagrams, then the shell's About, with the same static web assets set-up. The diagram readers are the
// fakes in timewarp-dev-tools-diagrams-test-providers, registered the way a real provider package would.
// The repository comes from Diagrams__RepositoryRoot, the debounce from Diagrams__DebounceMilliseconds.
#endregion

namespace TimeWarp.DevTools.Diagrams.TestHost;

public static class Program
{
  public static void Main(string[] args)
  {
    WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(args);
    webApplicationBuilder.WebHost.UseStaticWebAssets();
    webApplicationBuilder.AddTimeWarpDevTools(devToolsBuilder => devToolsBuilder.AddRepoExplorer().AddDiagrams());
    webApplicationBuilder.Services.AddFakeDiagramProviders();
    webApplicationBuilder.Services.AddGeneratedMediator<ClientPipeline>();

    WebApplication webApplication = webApplicationBuilder.Build();
    webApplication.MapStaticAssets();
    webApplication.MapTimeWarpDevTools();
    webApplication.Run();
  }
}
