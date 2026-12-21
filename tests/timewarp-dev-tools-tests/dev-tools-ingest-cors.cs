#!/usr/bin/env -S dotnet --
#:sdk Microsoft.NET.Sdk.Web
#:package TimeWarp.Jaribu
#:package Shouldly
#:package Microsoft.AspNetCore.TestHost
#:package TimeWarp.Mediator
#:package TimeWarp.Mediator.Generators
#:project $(SourceDirectory)timewarp-dev-tools-shell/timewarp-dev-tools-shell.csproj
#:project $(SourceDirectory)timewarp-dev-tools-state/timewarp-dev-tools-state.csproj
#:project $(SourceDirectory)timewarp-dev-tools-repo-explorer/timewarp-dev-tools-repo-explorer.csproj
#:project $(SourceDirectory)timewarp-dev-tools-diagrams/timewarp-dev-tools-diagrams.csproj
#:property PublishAot=false

#region Purpose
// Proves ingest CORS allows a configured Development origin and refuses everything else.
#endregion

#region Design
// The policy is read when the host starts. Tests clear TIMEWARP_STATE_DEVTOOLS_CORS_ORIGINS so the
// machine cannot widen it, and set TimeWarp:State:DevTools:CorsOrigins. Allow headers belong on
// POST /ingest/spans and POST /ingest/manifest only. A post with no Origin still succeeds.
// The collection project references every plugin. Its mediator registers every MediatorAssembly
// handler, and Development validates that graph when the host builds. Load, Open, and Reload take
// RepositoryExplorer, so this host calls AddRepoExplorer; the Diagrams actions take
// DiagramWorkspace, so it calls AddDiagrams. State stays the first plugin, so "/" is the inspector.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace DevToolsIngestCors_
{
  using System.Net;
  using System.Net.Http.Headers;
  using System.Text;
  using Microsoft.AspNetCore.Builder;
  using Microsoft.AspNetCore.Hosting;
  using Microsoft.AspNetCore.TestHost;
  using Microsoft.Extensions.Configuration;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.Hosting;
  using TimeWarp.DevTools.Diagrams;
  using TimeWarp.DevTools.RepoExplorer;
  using TimeWarp.DevTools.Shell;
  using TimeWarp.DevTools.State;
  using TimeWarp.Mediator.Generated;
  using TimeWarp.State;

  [TestTag("State")]
  public class Post_Given_
  {
    private const string AllowedOrigin = "https://wasm.example:8443";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Post_Given_>();

    public static async Task ConfiguredDevelopmentOrigin_Should_AllowTheIngestPosts()
    {
      await using CorsSession corsSession = await CorsSession.OpenAsync(AllowedOrigin + "/counter", Environments.Development);

      using HttpResponseMessage spanHttpResponseMessage = await PostAsync(corsSession.SessionHttpClient, SpanIngestEndpoint.Route, AllowedOrigin);
      spanHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      spanHttpResponseMessage.Headers.GetValues("Access-Control-Allow-Origin").ShouldContain(AllowedOrigin);

      using HttpResponseMessage manifestHttpResponseMessage = await PostAsync(corsSession.SessionHttpClient, ManifestIngestEndpoint.Route, AllowedOrigin);
      manifestHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      manifestHttpResponseMessage.Headers.GetValues("Access-Control-Allow-Origin").ShouldContain(AllowedOrigin);
    }

    public static async Task UnconfiguredOrigin_Should_StayOpenWithoutAllowHeaders()
    {
      await using CorsSession corsSession = await CorsSession.OpenAsync(AllowedOrigin, Environments.Development);

      using HttpResponseMessage httpResponseMessage = await PostAsync(corsSession.SessionHttpClient, SpanIngestEndpoint.Route, "https://evil.example");

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      Allows(httpResponseMessage, "https://evil.example").ShouldBeFalse();
    }

    public static async Task NoConfiguredOrigin_Should_AllowNothing()
    {
      await using CorsSession corsSession = await CorsSession.OpenAsync(null, Environments.Development);

      using HttpResponseMessage httpResponseMessage = await PostAsync(corsSession.SessionHttpClient, SpanIngestEndpoint.Route, AllowedOrigin);

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      Allows(httpResponseMessage, AllowedOrigin).ShouldBeFalse();
    }

    public static async Task Production_Should_AllowNothingEvenWhenOriginsAreConfigured()
    {
      await using CorsSession corsSession = await CorsSession.OpenAsync(AllowedOrigin, Environments.Production);

      using HttpResponseMessage httpResponseMessage = await PostAsync(corsSession.SessionHttpClient, SpanIngestEndpoint.Route, AllowedOrigin);

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      Allows(httpResponseMessage, AllowedOrigin).ShouldBeFalse();
    }

    public static async Task AllowedOriginPreflight_Should_AnswerPrivateNetworkAccess()
    {
      await using CorsSession corsSession = await CorsSession.OpenAsync(AllowedOrigin, Environments.Development);
      using HttpRequestMessage httpRequestMessage = Preflight(SpanIngestEndpoint.Route, AllowedOrigin, privateNetwork: true);

      using HttpResponseMessage httpResponseMessage = await corsSession.SessionHttpClient.SendAsync(httpRequestMessage);

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.NoContent);
      httpResponseMessage.Headers.GetValues("Access-Control-Allow-Origin").ShouldContain(AllowedOrigin);
      httpResponseMessage.Headers.GetValues("Access-Control-Allow-Private-Network").ShouldContain("true");
    }

    public static async Task PolicyOffPreflight_Should_OmitPrivateNetworkAccess()
    {
      await using CorsSession corsSession = await CorsSession.OpenAsync(null, Environments.Development);
      using HttpRequestMessage httpRequestMessage = Preflight(SpanIngestEndpoint.Route, AllowedOrigin, privateNetwork: true);

      using HttpResponseMessage httpResponseMessage = await corsSession.SessionHttpClient.SendAsync(httpRequestMessage);

      httpResponseMessage.Headers.Contains("Access-Control-Allow-Private-Network").ShouldBeFalse();
      Allows(httpResponseMessage, AllowedOrigin).ShouldBeFalse();
    }

    public static async Task NonIngestRoute_Should_HaveNoAllowHeaders()
    {
      await using CorsSession corsSession = await CorsSession.OpenAsync(AllowedOrigin, Environments.Development);
      using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, "/");
      httpRequestMessage.Headers.TryAddWithoutValidation("Origin", AllowedOrigin);

      using HttpResponseMessage httpResponseMessage = await corsSession.SessionHttpClient.SendAsync(httpRequestMessage);

      httpResponseMessage.Headers.Contains("Access-Control-Allow-Origin").ShouldBeFalse();
      httpResponseMessage.Headers.Contains("Access-Control-Allow-Private-Network").ShouldBeFalse();

      using HttpRequestMessage negotiateHttpRequestMessage = Preflight("/_blazor/negotiate", AllowedOrigin, privateNetwork: true);
      using HttpResponseMessage negotiateHttpResponseMessage = await corsSession.SessionHttpClient.SendAsync(negotiateHttpRequestMessage);
      negotiateHttpResponseMessage.Headers.Contains("Access-Control-Allow-Origin").ShouldBeFalse();
      negotiateHttpResponseMessage.Headers.Contains("Access-Control-Allow-Private-Network").ShouldBeFalse();
    }

    public static async Task MissingOrigin_Should_StillAnswer200()
    {
      await using CorsSession corsSession = await CorsSession.OpenAsync(AllowedOrigin, Environments.Development);
      using StringContent stringContent = new("""{"Spans":[]}""", Encoding.UTF8, "application/json");

      using HttpResponseMessage httpResponseMessage = await corsSession.SessionHttpClient.PostAsync(new Uri(SpanIngestEndpoint.Route, UriKind.Relative), stringContent);

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static bool Allows(HttpResponseMessage httpResponseMessage, string origin) =>
      httpResponseMessage.Headers.TryGetValues("Access-Control-Allow-Origin", out IEnumerable<string>? values)
      && values.Contains(origin, StringComparer.Ordinal);

    private static async Task<HttpResponseMessage> PostAsync(HttpClient httpClient, string route, string origin)
    {
      using HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, route)
      {
        Content = new StringContent("""{"Spans":[]}""", Encoding.UTF8, "application/json")
      };
      if (route == ManifestIngestEndpoint.Route)
      {
        httpRequestMessage.Content = new StringContent("""{"Manifests":[]}""", Encoding.UTF8, "application/json");
      }

      httpRequestMessage.Headers.TryAddWithoutValidation("Origin", origin);
      httpRequestMessage.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
      return await httpClient.SendAsync(httpRequestMessage);
    }

    private static HttpRequestMessage Preflight(string route, string origin, bool privateNetwork)
    {
      HttpRequestMessage httpRequestMessage = new(HttpMethod.Options, route);
      httpRequestMessage.Headers.TryAddWithoutValidation("Origin", origin);
      httpRequestMessage.Headers.TryAddWithoutValidation("Access-Control-Request-Method", "POST");
      httpRequestMessage.Headers.TryAddWithoutValidation("Access-Control-Request-Headers", "content-type");
      if (privateNetwork)
      {
        httpRequestMessage.Headers.TryAddWithoutValidation("Access-Control-Request-Private-Network", "true");
      }

      return httpRequestMessage;
    }
  }

  file sealed class CorsSession : IAsyncDisposable
  {
  private readonly string? PreviousOrigins;
  public HttpClient SessionHttpClient { get; }
  private readonly WebApplication HostWebApplication;

  private CorsSession(WebApplication webApplication, HttpClient httpClient, string? previousOrigins)
  {
    HostWebApplication = webApplication;
    SessionHttpClient = httpClient;
    PreviousOrigins = previousOrigins;
  }

  public static async Task<CorsSession> OpenAsync(string? origins, string environment)
  {
    string? previousOrigins = Environment.GetEnvironmentVariable(DevToolsIngestCors.OriginsEnvironmentVariable);
    Environment.SetEnvironmentVariable(DevToolsIngestCors.OriginsEnvironmentVariable, null);
    try
    {
      WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
      webApplicationBuilder.WebHost.UseTestServer();
      if (origins is not null)
      {
        webApplicationBuilder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
          [DevToolsIngestCors.OriginsConfigurationKey] = origins
        });
      }

      webApplicationBuilder.AddTimeWarpDevTools(devToolsBuilder => devToolsBuilder.AddState().AddRepoExplorer().AddDiagrams());
      webApplicationBuilder.Services.AddGeneratedMediator<ClientPipeline>();

      WebApplication webApplication = webApplicationBuilder.Build();
      webApplication.MapTimeWarpDevTools();
      await webApplication.StartAsync();
      return new CorsSession(webApplication, webApplication.GetTestClient(), previousOrigins);
    }
    catch
    {
      Environment.SetEnvironmentVariable(DevToolsIngestCors.OriginsEnvironmentVariable, previousOrigins);
      throw;
    }
  }

  public async ValueTask DisposeAsync()
  {
    SessionHttpClient.Dispose();
    await HostWebApplication.DisposeAsync();
    Environment.SetEnvironmentVariable(DevToolsIngestCors.OriginsEnvironmentVariable, PreviousOrigins);
  }
  }
}
