#region Purpose
// Standalone TimeWarp DevTools host: the shell with no AppHost and no inspected app.
#endregion

#region Design
// The software-factory view watches the machine, not one app, so DevTools must run on its own:
// `dotnet run --project source/timewarp-dev-tools-host`. The host registers the Repo Explorer, then
// the shell's built-in About plugin, so `/` opens the Repo Explorer. AddRepoExplorer() takes no
// path: the plugin reads RepoExplorer:RepositoryRoot from configuration, which `dev run [path]` sets
// through the environment variable RepoExplorer__RepositoryRoot; with no value the page shows the
// plugin's missing-path message and its repository chooser, and the host still serves About.
// The host bundles only plugins with no domain dependency (RFC task 017, decision 5A): a domain
// viewer here would make timewarp-dev-tools consume a domain package and close a repository ring.
// So it does not add Diagrams, whose drawings all come from domain providers. The host that shows
// diagrams with one command is timewarp-ganda's DevTools host (`dotnet run --project
// source/timewarp-ganda-dev-tools-host` in that repository), which composes Diagrams with the
// Ramani and Muundo providers (timewarp-ganda task 837). State is not registered: it needs an
// app that posts to it. A host that wants more plugins references their packages and adds them in
// the AddTimeWarpDevTools callback.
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
    webApplicationBuilder.AddTimeWarpDevTools(devToolsBuilder => devToolsBuilder.AddRepoExplorer());
    webApplicationBuilder.Services.AddGeneratedMediator<ClientPipeline>();

    WebApplication webApplication = webApplicationBuilder.Build();
    webApplication.MapStaticAssets();
    webApplication.MapTimeWarpDevTools();
    webApplication.Run();
  }
}
