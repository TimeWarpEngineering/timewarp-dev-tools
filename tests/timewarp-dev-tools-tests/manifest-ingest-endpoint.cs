#!/usr/bin/env -S dotnet --
#:sdk Microsoft.NET.Sdk.Web
#:package TimeWarp.Jaribu
#:package Shouldly
#:package Microsoft.AspNetCore.TestHost
#:package TimeWarp.Mediator
#:package TimeWarp.Mediator.Generators
#:project $(SourceDirectory)timewarp-dev-tools-shell/timewarp-dev-tools-shell.csproj
#:project $(SourceDirectory)timewarp-dev-tools-state/timewarp-dev-tools-state.csproj
#:property PublishAot=false

#region Purpose
// Proves POST /ingest/manifest keeps the inspector's status codes, skip rules, and schema rule.
#endregion

#region Design
// Invalid manifest entries are skipped. The response body is how many were stored. A missing
// SchemaVersion, 0, and the Export package's IngestSchema.CurrentVersion are accepted; CurrentVersion + 1
// is 400. The publisher that lives in timewarp-state is not this plugin.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace ManifestIngestEndpoint_
{
  using System.Net;
  using System.Net.Http.Json;
  using System.Text;
  using Microsoft.AspNetCore.Builder;
  using Microsoft.AspNetCore.Hosting;
  using Microsoft.AspNetCore.TestHost;
  using Microsoft.Extensions.DependencyInjection;
  using TimeWarp.DevTools.Shell;
  using TimeWarp.DevTools.State;
  using TimeWarp.Mediator.Generated;
  using TimeWarp.State;
  using TimeWarp.State.DevTools.Export;

  [TestTag("State")]
  public class Post_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<Post_Given_>();

    public static async Task ValidManifest_Should_StoreTheAssembly()
    {
      (WebApplication webApplication, HttpClient sourceHttpClient) = await ManifestHost.StartAsync();
      await using WebApplication startedWebApplication = webApplication;
      using HttpClient httpClient = sourceHttpClient;
      ManifestIngestDocument manifestIngestDocument = Document(CounterManifest("App"));

      using HttpResponseMessage httpResponseMessage = await PostAsync(httpClient, manifestIngestDocument);

      httpResponseMessage.EnsureSuccessStatusCode();
      (await httpResponseMessage.Content.ReadFromJsonAsync<int>()).ShouldBe(1);
      StateManifest stateManifest = webApplication.Services.GetRequiredService<InspectorManifest>().Snapshot().ShouldHaveSingleItem();
      stateManifest.AssemblyName.ShouldBe("App");
      stateManifest.States[0].Name.ShouldBe("CounterState");
      stateManifest.States[0].Actions[0].CatalogName.ShouldBe("Counter.Add");
    }

    public static async Task NonJsonContentType_Should_Answer415()
    {
      HttpStatusCode httpStatusCode = await PostStatusAsync("""{"Manifests":[]}""", "text/plain");

      httpStatusCode.ShouldBe(HttpStatusCode.UnsupportedMediaType);
    }

    public static async Task OversizedBody_Should_Answer413()
    {
      string padding = new('x', ManifestIngestEndpoint.MaxBodyBytes + 1024);
      HttpStatusCode httpStatusCode = await PostStatusAsync($$"""{"Manifests":[],"Pad":"{{padding}}"}""");

      httpStatusCode.ShouldBe(HttpStatusCode.RequestEntityTooLarge);
    }

    public static async Task MalformedJson_Should_Answer400()
    {
      HttpStatusCode httpStatusCode = await PostStatusAsync("{not json");

      httpStatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    public static async Task NullManifests_Should_Answer400()
    {
      HttpStatusCode httpStatusCode = await PostStatusAsync("""{"Manifests":null}""");

      httpStatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    public static async Task InvalidEntries_Should_BeSkipped()
    {
      (WebApplication webApplication, HttpClient sourceHttpClient) = await ManifestHost.StartAsync();
      await using WebApplication startedWebApplication = webApplication;
      using HttpClient httpClient = sourceHttpClient;
      ManifestIngestDocument manifestIngestDocument = new();
      manifestIngestDocument.Manifests.Add("not json");
      manifestIngestDocument.Manifests.Add("""{"states":[]}""");
      manifestIngestDocument.Manifests.Add("[]");
      manifestIngestDocument.Manifests.Add(null!);
      manifestIngestDocument.Manifests.Add(new string('x', ManifestIngestEndpoint.MaxManifestLength + 1));
      manifestIngestDocument.Manifests.Add(CounterManifest("Good"));

      using HttpResponseMessage httpResponseMessage = await PostAsync(httpClient, manifestIngestDocument);

      httpResponseMessage.EnsureSuccessStatusCode();
      (await httpResponseMessage.Content.ReadFromJsonAsync<int>()).ShouldBe(1);
      webApplication.Services.GetRequiredService<InspectorManifest>().Snapshot().Select(stateManifest => stateManifest.AssemblyName).ShouldBe(["Good"]);
    }

    public static async Task TooManyManifests_Should_StopAtTheCap()
    {
      (WebApplication webApplication, HttpClient sourceHttpClient) = await ManifestHost.StartAsync();
      await using WebApplication startedWebApplication = webApplication;
      using HttpClient httpClient = sourceHttpClient;
      ManifestIngestDocument manifestIngestDocument = new();
      for (int index = 0; index < ManifestIngestEndpoint.MaxManifestsPerRequest + 5; index++)
      {
        manifestIngestDocument.Manifests.Add(CounterManifest("App" + index.ToString(System.Globalization.CultureInfo.InvariantCulture)));
      }

      using HttpResponseMessage httpResponseMessage = await PostAsync(httpClient, manifestIngestDocument);

      httpResponseMessage.EnsureSuccessStatusCode();
      (await httpResponseMessage.Content.ReadFromJsonAsync<int>()).ShouldBe(ManifestIngestEndpoint.MaxManifestsPerRequest);
    }

    public static async Task MissingSchemaVersion_Should_AcceptAsVersion1()
    {
      HttpStatusCode httpStatusCode = await PostStatusAsync("""{"Manifests":[]}""");

      httpStatusCode.ShouldBe(HttpStatusCode.OK);
    }

    public static async Task ZeroSchemaVersion_Should_AcceptAsVersion1()
    {
      HttpStatusCode httpStatusCode = await PostStatusAsync("""{"SchemaVersion":0,"Manifests":[]}""");

      httpStatusCode.ShouldBe(HttpStatusCode.OK);
    }

    public static async Task CurrentSchemaVersion_Should_Accept()
    {
      HttpStatusCode httpStatusCode = await PostStatusAsync($$"""{"SchemaVersion":{{IngestSchema.CurrentVersion}},"Manifests":[]}""");

      httpStatusCode.ShouldBe(HttpStatusCode.OK);
    }

    public static async Task RejectedSchemaVersion_Should_Answer400()
    {
      int rejected = IngestSchema.CurrentVersion + 1;
      (WebApplication webApplication, HttpClient sourceHttpClient) = await ManifestHost.StartAsync();
      await using WebApplication startedWebApplication = webApplication;
      using HttpClient httpClient = sourceHttpClient;

      HttpStatusCode httpStatusCode = await PostStatusAsync(httpClient, $$"""{"SchemaVersion":{{rejected}},"Manifests":[]}""");

      httpStatusCode.ShouldBe(HttpStatusCode.BadRequest);
      webApplication.Services.GetRequiredService<InspectorManifest>().Snapshot().ShouldBeEmpty();
    }

    public static async Task NonIntegerSchemaVersion_Should_Answer400()
    {
      HttpStatusCode httpStatusCode = await PostStatusAsync("""{"SchemaVersion":"1","Manifests":[]}""");

      httpStatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    public static async Task UnknownField_Should_BeIgnored()
    {
      HttpStatusCode httpStatusCode = await PostStatusAsync("""{"Manifests":[],"NotAField":true}""");

      httpStatusCode.ShouldBe(HttpStatusCode.OK);
    }

    internal static string CounterManifest(string assembly) =>
      $$"""{"version":1,"assembly":"{{assembly}}","states":[{"type":"App.CounterState","name":"CounterState","persistent":null,"clone":"generated","actions":[{"type":"App.CounterState+AddActionSet+Action","name":"AddActionSet.Action","method":"Add","parameters":[{"name":"amount","type":"int","default":"1","required":false}],"catalog":"Counter.Add","tracked":false}]}]}""";

    private static ManifestIngestDocument Document(params string[] manifests) =>
      new()
      {
        Manifests = [.. manifests]
      };

    private static Task<HttpResponseMessage> PostAsync(HttpClient httpClient, ManifestIngestDocument manifestIngestDocument) =>
      httpClient.PostAsJsonAsync(ManifestIngestEndpoint.Route, manifestIngestDocument, ManifestIngestJsonContext.Default.ManifestIngestDocument);

    private static async Task<HttpStatusCode> PostStatusAsync(string json, string mediaType = "application/json")
    {
      (WebApplication webApplication, HttpClient sourceHttpClient) = await ManifestHost.StartAsync();
      await using WebApplication startedWebApplication = webApplication;
      using HttpClient httpClient = sourceHttpClient;
      return await PostStatusAsync(httpClient, json, mediaType);
    }

    private static async Task<HttpStatusCode> PostStatusAsync(HttpClient httpClient, string json, string mediaType = "application/json")
    {
      using StringContent stringContent = new(json, Encoding.UTF8, mediaType);
      using HttpResponseMessage httpResponseMessage = await httpClient.PostAsync(new Uri(ManifestIngestEndpoint.Route, UriKind.Relative), stringContent);
      return httpResponseMessage.StatusCode;
    }
  }

  [TestTag("State")]
  public class InspectorManifest_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<InspectorManifest_Given_>();

    public static async Task SameAssembly_Should_ReplaceAndRaiseChanged()
    {
      InspectorManifest inspectorManifest = new();
      int changes = 0;
      inspectorManifest.Changed += () => changes++;

      inspectorManifest.Set(StateManifest.Parse(Post_Given_.CounterManifest("App"))).ShouldBeTrue();
      inspectorManifest.Set(StateManifest.Parse("""{"version":1,"assembly":"App","states":[]}""")).ShouldBeTrue();

      changes.ShouldBe(2);
      StateManifest stateManifest = inspectorManifest.Snapshot().ShouldHaveSingleItem();
      stateManifest.States.Count.ShouldBe(0);
      await Task.CompletedTask;
    }

    public static async Task Batch_Should_RaiseChangedOnce()
    {
      InspectorManifest inspectorManifest = new();
      int changes = 0;
      inspectorManifest.Changed += () => changes++;

      inspectorManifest.SetAll
      (
        [
          StateManifest.Parse(Post_Given_.CounterManifest("A")),
          StateManifest.Parse(Post_Given_.CounterManifest("B")),
          StateManifest.Parse(Post_Given_.CounterManifest("A"))
        ]
      ).ShouldBe(3);

      changes.ShouldBe(1);
      inspectorManifest.Snapshot().Select(stateManifest => stateManifest.AssemblyName).ShouldBe(["A", "B"]);
      inspectorManifest.SetAll([]).ShouldBe(0);
      changes.ShouldBe(1);
      await Task.CompletedTask;
    }

    public static async Task NewAssemblyPastTheCap_Should_BeRefused()
    {
      InspectorManifest inspectorManifest = new();
      for (int index = 0; index < InspectorManifest.MaxAssemblies; index++)
      {
        inspectorManifest.Set(StateManifest.Parse(Post_Given_.CounterManifest("App" + index.ToString(System.Globalization.CultureInfo.InvariantCulture)))).ShouldBeTrue();
      }

      inspectorManifest.Set(StateManifest.Parse(Post_Given_.CounterManifest("Extra"))).ShouldBeFalse();
      inspectorManifest.Set(StateManifest.Parse(Post_Given_.CounterManifest("App0"))).ShouldBeTrue();
      inspectorManifest.Snapshot().Count.ShouldBe(InspectorManifest.MaxAssemblies);
      await Task.CompletedTask;
    }
  }

  file static class ManifestHost
  {
  public static async Task<(WebApplication HostWebApplication, HttpClient SessionHttpClient)> StartAsync()
  {
    WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
    webApplicationBuilder.WebHost.UseTestServer();
    webApplicationBuilder.AddTimeWarpDevTools(devToolsBuilder => devToolsBuilder.AddState());
    webApplicationBuilder.Services.AddGeneratedMediator<ClientPipeline>();

    WebApplication webApplication = webApplicationBuilder.Build();
    webApplication.MapTimeWarpDevTools();
    await webApplication.StartAsync();
    return (webApplication, webApplication.GetTestClient());
  }
}
}
