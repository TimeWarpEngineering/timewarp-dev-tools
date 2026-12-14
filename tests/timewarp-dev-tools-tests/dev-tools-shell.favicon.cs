#!/usr/bin/env -S dotnet --
#:sdk Microsoft.NET.Sdk.Web
#:package TimeWarp.Jaribu
#:package Shouldly
#:package Microsoft.AspNetCore.TestHost
#:package TimeWarp.Mediator
#:package TimeWarp.Mediator.Generators
#:project $(SourceDirectory)timewarp-dev-tools-shell/timewarp-dev-tools-shell.csproj
#:property PublishAot=false

#region Purpose
// The shell's page head links the TimeWarp Software favicon, and a host that calls MapStaticAssets
// serves that link as the PNG packed in the shell's static web assets, with no host configuration.
#endregion

#region Design
// One TestServer host per class (SetupOnce / CleanUpOnce), set up the way the standalone host is:
// UseStaticWebAssets, MapStaticAssets, then MapTimeWarpDevTools with only the built-in About plugin.
// MapStaticAssets reads {ApplicationName}.staticwebassets.endpoints.json beside the entry assembly.
// A standalone run of this file is a Web SDK app and writes that file. CI compiles this file into
// timewarp-dev-tools-tests, so that project imports the static web assets SDK in Root mode and
// writes timewarp-dev-tools-tests.staticwebassets.endpoints.json (and the runtime manifest
// UseStaticWebAssets reads). Root mode is what gives the shell asset its _content/ route.
// The link is read from the server prerender HTML of "/". Its href is the fingerprinted URL that
// Assets[...] resolved, so the fetch proves the shell's _content path maps through MapStaticAssets.
// The served bytes are compared with source/timewarp-dev-tools-shell/wwwroot/favicon.png, found by
// walking up from this source file (CallerFilePath) to the folder that holds timewarp-dev-tools.slnx.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace DevToolsShellFavicon_
{
  using System.Net;
  using System.Text.RegularExpressions;
  using Microsoft.AspNetCore.Builder;
  using Microsoft.AspNetCore.Hosting;
  using Microsoft.AspNetCore.TestHost;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.Hosting;
  using TimeWarp.DevTools.Shell;
  using TimeWarp.Mediator.Generated;
  using TimeWarp.State;

  [TestTag("Shell")]
  public partial class Favicon_Given_
  {
    private static WebApplication? HostWebApplication;
    private static HttpClient? HostHttpClient;

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Favicon_Given_>();

    public static async Task SetupOnce()
    {
      WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
      webApplicationBuilder.WebHost.UseTestServer();
      webApplicationBuilder.WebHost.UseStaticWebAssets();
      webApplicationBuilder.AddTimeWarpDevTools();
      webApplicationBuilder.Services.AddGeneratedMediator<ClientPipeline>();

      HostWebApplication = webApplicationBuilder.Build();
      HostWebApplication.MapStaticAssets();
      HostWebApplication.MapTimeWarpDevTools();
      await HostWebApplication.StartAsync();
      HostHttpClient = HostWebApplication.GetTestClient();
    }

    public static async Task CleanUpOnce()
    {
      HostHttpClient?.Dispose();
      HostHttpClient = null;
      if (HostWebApplication is not null)
      {
        await HostWebApplication.DisposeAsync();
        HostWebApplication = null;
      }
    }

    public static async Task Page_Should_LinkPngIcon()
    {
      string html = await GetPageAsync("/");

      IconHref(html).ShouldStartWith("_content/TimeWarp.DevTools.Shell/favicon");
    }

    public static async Task IconHref_Should_ServeShellFaviconPng()
    {
      string html = await GetPageAsync("/");
      string iconHref = IconHref(html);

      using HttpResponseMessage httpResponseMessage = await HostHttpClient!.GetAsync(new Uri("/" + iconHref, UriKind.Relative));

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      httpResponseMessage.Content.Headers.ContentType?.MediaType.ShouldBe("image/png");
      byte[] served = await httpResponseMessage.Content.ReadAsByteArrayAsync();
      served.ShouldNotBeEmpty();
      byte[] expected = await File.ReadAllBytesAsync(FaviconPath());
      served.ShouldBe(expected);
    }

    private static string IconHref(string html)
    {
      Match match = IconLinkRegex().Match(html);
      match.Success.ShouldBeTrue("The page has no <link rel=\"icon\" type=\"image/png\" href=\"...\"> tag.");
      return match.Groups["href"].Value;
    }

    private static async Task<string> GetPageAsync(string path)
    {
      using HttpResponseMessage httpResponseMessage = await HostHttpClient!.GetAsync(new Uri(path, UriKind.Relative));
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      return await httpResponseMessage.Content.ReadAsStringAsync();
    }

    private static string FaviconPath() =>
      Path.Combine(RepoRoot(), "source", "timewarp-dev-tools-shell", "wwwroot", "favicon.png");

    private static string RepoRoot([CallerFilePath] string callerPath = "")
    {
      DirectoryInfo? directoryInfo = new FileInfo(callerPath).Directory;
      while (directoryInfo is not null && !File.Exists(Path.Combine(directoryInfo.FullName, "timewarp-dev-tools.slnx")))
      {
        directoryInfo = directoryInfo.Parent;
      }

      return directoryInfo?.FullName ?? throw new InvalidOperationException($"No timewarp-dev-tools.slnx above {callerPath}.");
    }

    [GeneratedRegex("<link rel=\"icon\" type=\"image/png\" href=\"(?<href>[^\"]+)\"")]
    private static partial Regex IconLinkRegex();
  }
}
