#region Purpose
// Standalone TimeWarp DevTools host: the shell with no AppHost and no inspected app.
#endregion

#region Design
// The software-factory view watches the machine, not one app, so DevTools must run on its own:
// `dotnet run --project source/timewarp-dev-tools-host`. The host registers the Repo Explorer and
// the Diagrams plugin, then the shell's built-in About plugin, so `/` opens the Repo Explorer.
// AddRepoExplorer() takes no path: the plugin reads RepoExplorer:RepositoryRoot from configuration.
// AddDiagrams() takes no path either: it reads Diagrams:RepositoryRoot, then the same
// RepoExplorer:RepositoryRoot, so `dev run [path]` opens one repository in both. `dev run [path]` sets
// it through the environment variable RepoExplorer__RepositoryRoot; with no value the page shows
// the plugin's missing-path message and its repository chooser, and the host still serves About. State is not registered: it
// needs an app that posts to it. A host that wants more plugins references their packages and adds
// them in the AddTimeWarpDevTools callback.
// Development only, no authentication. Without ASPNETCORE_URLS Kestrel binds localhost; the launch
// profile pins http://localhost:5290. UseStaticWebAssets attaches the static web assets manifest in
// every environment so MapStaticAssets finds _framework/blazor.web.js and the shell's _content
// files when the host is started from its build output.
#endregion

namespace TimeWarp.DevTools.Host;

public static class Program
{
  public static void Main(string[] args)
  {
    WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(args);
    webApplicationBuilder.WebHost.UseStaticWebAssets();
    webApplicationBuilder.AddTimeWarpDevTools(devtools => devtools.AddRepoExplorer().AddDiagrams());
    webApplicationBuilder.Services.AddGeneratedMediator<ClientPipeline>();

    WebApplication webApplication = webApplicationBuilder.Build();
    webApplication.MapStaticAssets();
    webApplication.MapTimeWarpDevTools();
    webApplication.Run();
  }
}
