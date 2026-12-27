#!/usr/bin/env -S dotnet --
#:sdk Microsoft.NET.Sdk.Web
#:package TimeWarp.Jaribu
#:package Shouldly
#:package Microsoft.AspNetCore.TestHost
#:package TimeWarp.Mediator
#:package TimeWarp.Mediator.Generators
#:project $(SourceDirectory)timewarp-dev-tools-shell/timewarp-dev-tools-shell.csproj
#:project $(SourceDirectory)timewarp-dev-tools-state/timewarp-dev-tools-state.csproj
#:project $(TestsDirectory)timewarp-dev-tools-test-support/timewarp-dev-tools-test-support.csproj
#:property PublishAot=false

#region Purpose
// Proves POST /ingest/spans keeps the inspector's status codes, body cap, and schema rule.
#endregion

#region Design
// The accepted-version rule is the Export package's IngestSchema; every version in these tests is
// written against IngestSchema.CurrentVersion, so a pin that moves the constant moves the tests.
// A missing SchemaVersion, 0, and CurrentVersion are accepted. CurrentVersion + 1 and a non-integer
// SchemaVersion are 400. Unknown JSON fields stay ignored.
// Tag names in the posted document are the public constants on InspectorCapture.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace SpanIngestEndpoint_
{
  using TimeWarp.DevTools.TestSupport;
  using System.Net;
  using System.Net.Http.Headers;
  using System.Net.Http.Json;
  using System.Text;
  using Microsoft.AspNetCore.Builder;
  using Microsoft.AspNetCore.Hosting;
  using Microsoft.AspNetCore.TestHost;
  using Microsoft.Extensions.DependencyInjection;
  using TimeWarp.DevTools.Shell;
  using TimeWarp.DevTools.State;
  using TimeWarp.DevTools.State.Features.Inspector;
  using TimeWarp.Mediator.Generated;
  using TimeWarp.State;
  using TimeWarp.State.DevTools.Export;

  [TestTag("State")]
  public class Post_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<Post_Given_>();

    public static async Task NonJsonContentType_Should_Answer415()
    {
      (WebApplication webApplication, HttpClient sourceHttpClient) = await IngestHost.StartAsync();
      await using WebApplication startedWebApplication = webApplication;
      using HttpClient httpClient = sourceHttpClient;
      using StringContent stringContent = new("""{"Spans":[]}""", Encoding.UTF8, "text/plain");

      HttpResponseMessage httpResponseMessage = await httpClient.PostAsync(new Uri(SpanIngestEndpoint.Route, UriKind.Relative), stringContent);

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.UnsupportedMediaType);
      webApplication.Services.GetRequiredService<InspectorLog>().OversizedBatchCount.ShouldBe(0);
    }

    public static async Task OversizedBody_Should_Answer413()
    {
      (WebApplication webApplication, HttpClient sourceHttpClient) = await IngestHost.StartAsync();
      await using WebApplication startedWebApplication = webApplication;
      using HttpClient httpClient = sourceHttpClient;
      string padding = new('x', SpanIngestEndpoint.MaxBodyBytes + 1024);
      using StringContent stringContent = new($$"""{"Spans":[],"Pad":"{{padding}}"}""", Encoding.UTF8, "application/json");

      HttpResponseMessage httpResponseMessage = await httpClient.PostAsync(new Uri(SpanIngestEndpoint.Route, UriKind.Relative), stringContent);

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.RequestEntityTooLarge);
      InspectorLog inspectorLog = webApplication.Services.GetRequiredService<InspectorLog>();
      inspectorLog.OversizedBatchCount.ShouldBe(1);
      inspectorLog.Snapshot().ShouldBeEmpty();
    }

    public static async Task ChunkedOversizedBody_Should_Answer413()
    {
      (WebApplication webApplication, HttpClient sourceHttpClient) = await IngestHost.StartAsync();
      await using WebApplication startedWebApplication = webApplication;
      using HttpClient httpClient = sourceHttpClient;
      string padding = new('x', SpanIngestEndpoint.MaxBodyBytes + 1024);
      byte[] bytes = Encoding.UTF8.GetBytes($$"""{"Spans":[],"Pad":"{{padding}}"}""");
      using HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, SpanIngestEndpoint.Route)
      {
        Content = new ChunkedContent(bytes)
      };
      httpRequestMessage.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

      HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.RequestEntityTooLarge);
      InspectorLog inspectorLog = webApplication.Services.GetRequiredService<InspectorLog>();
      inspectorLog.OversizedBatchCount.ShouldBe(1);
      inspectorLog.Snapshot().ShouldBeEmpty();
    }

    public static async Task NullSpans_Should_Answer400()
    {
      HttpStatusCode httpStatusCode = await PostStatusAsync("""{"Spans":null}""");

      httpStatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    public static async Task MalformedJson_Should_Answer400()
    {
      HttpStatusCode httpStatusCode = await PostStatusAsync("{not json");

      httpStatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    public static async Task MissingSchemaVersion_Should_AcceptAsVersion1()
    {
      PostResult postResult = await PostAsync("""{"Spans":[]}""");

      postResult.HttpStatusCode.ShouldBe(HttpStatusCode.OK);
      int.Parse(postResult.Body, System.Globalization.CultureInfo.InvariantCulture).ShouldBe(0);
    }

    public static async Task ZeroSchemaVersion_Should_AcceptAsVersion1()
    {
      PostResult postResult = await PostAsync("""{"SchemaVersion":0,"Spans":[]}""");

      postResult.HttpStatusCode.ShouldBe(HttpStatusCode.OK);
    }

    public static async Task CurrentSchemaVersion_Should_Accept()
    {
      string body = $$"""{"SchemaVersion":{{IngestSchema.CurrentVersion}},"Spans":[]}""";
      PostResult postResult = await PostAsync(body);

      postResult.HttpStatusCode.ShouldBe(HttpStatusCode.OK);
    }

    public static async Task UnknownField_Should_BeIgnored()
    {
      PostResult postResult = await PostAsync("""{"Spans":[],"NotAField":true}""");

      postResult.HttpStatusCode.ShouldBe(HttpStatusCode.OK);
    }

    public static async Task RejectedSchemaVersion_Should_Answer400()
    {
      int rejected = IngestSchema.CurrentVersion + 1;
      (WebApplication webApplication, HttpClient sourceHttpClient) = await IngestHost.StartAsync();
      await using WebApplication startedWebApplication = webApplication;
      using HttpClient httpClient = sourceHttpClient;
      using StringContent stringContent = new($$"""{"SchemaVersion":{{rejected}},"Spans":[]}""", Encoding.UTF8, "application/json");

      HttpResponseMessage httpResponseMessage = await httpClient.PostAsync(new Uri(SpanIngestEndpoint.Route, UriKind.Relative), stringContent);

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
      webApplication.Services.GetRequiredService<InspectorLog>().Snapshot().ShouldBeEmpty();
    }

    public static async Task NonIntegerSchemaVersion_Should_Answer400()
    {
      HttpStatusCode httpStatusCode = await PostStatusAsync("""{"SchemaVersion":"1","Spans":[]}""");

      httpStatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    public static async Task OutOfRangeTime_Should_UseEpochAndKeepTheWholeBatch()
    {
      (WebApplication webApplication, HttpClient sourceHttpClient) = await IngestHost.StartAsync();
      await using WebApplication startedWebApplication = webApplication;
      using HttpClient httpClient = sourceHttpClient;
      long maximum = DateTimeOffset.MaxValue.ToUnixTimeMilliseconds();
      SpanIngestDocument spanIngestDocument = new()
      {
        Spans = [AppSpan("LastValid", maximum), AppSpan("Overflow", maximum + 1), AppSpan("Next", 1)]
      };

      using HttpResponseMessage httpResponseMessage = await httpClient.PostAsJsonAsync
      (
        SpanIngestEndpoint.Route,
        spanIngestDocument,
        SpanIngestJsonContext.Default.SpanIngestDocument
      );

      httpResponseMessage.EnsureSuccessStatusCode();
      (await httpResponseMessage.Content.ReadFromJsonAsync<int>()).ShouldBe(3);
      webApplication.Services.GetRequiredService<InspectorLog>().Snapshot().Select(actionLogEntry => actionLogEntry.StartTimeUtc)
        .ShouldBe([DateTimeOffset.FromUnixTimeMilliseconds(maximum).UtcDateTime, DateTime.UnixEpoch, DateTime.UnixEpoch.AddMilliseconds(1)]);
    }

    public static async Task PausedBatch_Should_NotifyOnlyOnResumeAndIgnoreEmptyPosts()
    {
      (WebApplication webApplication, HttpClient sourceHttpClient) = await IngestHost.StartAsync();
      await using WebApplication startedWebApplication = webApplication;
      using HttpClient httpClient = sourceHttpClient;
      InspectorLog inspectorLog = webApplication.Services.GetRequiredService<InspectorLog>();
      inspectorLog.SetPaused(true);
      int changes = 0;
      inspectorLog.Changed += () => changes++;
      SpanIngestDocument spanIngestDocument = new() { Spans = [AppSpan("First"), AppSpan("Second")] };

      using HttpResponseMessage httpResponseMessage = await httpClient.PostAsJsonAsync
      (
        SpanIngestEndpoint.Route,
        spanIngestDocument,
        SpanIngestJsonContext.Default.SpanIngestDocument
      );

      httpResponseMessage.EnsureSuccessStatusCode();
      changes.ShouldBe(0);
      inspectorLog.Snapshot().ShouldBeEmpty();
      inspectorLog.SetPaused(false);
      changes.ShouldBe(1);
      inspectorLog.Snapshot().Select(actionLogEntry => actionLogEntry.ActionName).ShouldBe(["First", "Second"]);

      using HttpResponseMessage emptyHttpResponseMessage = await httpClient.PostAsJsonAsync
      (
        SpanIngestEndpoint.Route,
        new SpanIngestDocument(),
        SpanIngestJsonContext.Default.SpanIngestDocument
      );
      emptyHttpResponseMessage.EnsureSuccessStatusCode();
      changes.ShouldBe(1);
    }

    public static async Task TooManySpans_Should_StopAtTheCap()
    {
      (WebApplication webApplication, HttpClient sourceHttpClient) = await IngestHost.StartAsync();
      await using WebApplication startedWebApplication = webApplication;
      using HttpClient httpClient = sourceHttpClient;
      InspectorLog inspectorLog = webApplication.Services.GetRequiredService<InspectorLog>();
      List<long> observedSequences = [];
      inspectorLog.Changed += () => observedSequences.Add(inspectorLog.Snapshot()[^1].Sequence);
      SpanIngestDocument spanIngestDocument = new();
      for (int index = 0; index < SpanIngestEndpoint.MaxSpansPerRequest + 20; index++)
      {
        spanIngestDocument.Spans.Add(AppSpan("Action" + index.ToString(System.Globalization.CultureInfo.InvariantCulture)));
      }

      HttpResponseMessage httpResponseMessage = await httpClient.PostAsJsonAsync
      (
        SpanIngestEndpoint.Route,
        spanIngestDocument,
        SpanIngestJsonContext.Default.SpanIngestDocument
      );

      httpResponseMessage.EnsureSuccessStatusCode();
      (await httpResponseMessage.Content.ReadFromJsonAsync<int>()).ShouldBe(SpanIngestEndpoint.MaxSpansPerRequest);
      observedSequences.ShouldBe([SpanIngestEndpoint.MaxSpansPerRequest]);
      inspectorLog.Snapshot().Count.ShouldBe(InspectorLog.MaxEntries);
    }

    public static Task TaggedSpan_Should_RecordInspectorCaptureTags() =>
      AssertTaggedSpanAsync("PRERENDER", RenderKind.Prerender);

    public static Task InteractiveTag_Should_RecordInteractive() =>
      AssertTaggedSpanAsync("interactive", RenderKind.Interactive);

    public static Task UnrecognizedTag_Should_RecordUnknown() =>
      AssertTaggedSpanAsync("other", RenderKind.Unknown);

    public static Task MissingTag_Should_RecordUnknown() =>
      AssertTaggedSpanAsync(null, RenderKind.Unknown);

    private static async Task AssertTaggedSpanAsync(string? renderTag, RenderKind renderKind)
    {
      (WebApplication webApplication, HttpClient sourceHttpClient) = await IngestHost.StartAsync();
      await using WebApplication startedWebApplication = webApplication;
      using HttpClient httpClient = sourceHttpClient;
      Dictionary<string, string> attributes = new()
      {
        [InspectorCapture.ActionTagName] = "Increment",
        [InspectorCapture.StateTypeTagName] = "CounterState",
        [InspectorCapture.KindTagName] = "",
        [InspectorCapture.StoreTagName] = "store-1"
      };
      if (renderTag is not null)
      {
        attributes[InspectorCapture.RenderTagName] = renderTag;
      }

      SpanIngestDocument spanIngestDocument = new()
      {
        Spans =
        [
          new SpanIngestItem
          {
            Name = "CounterState.Increment",
            Status = "Ok",
            Attributes = attributes,
            Events =
            [
              new SpanIngestEvent
              {
                Name = InspectorCapture.SnapshotEventName,
                Attributes = new Dictionary<string, string>
                {
                  [InspectorCapture.SnapshotJsonTagName] = """{"count":1}"""
                }
              }
            ]
          }
        ]
      };

      HttpResponseMessage httpResponseMessage = await httpClient.PostAsJsonAsync
      (
        SpanIngestEndpoint.Route,
        spanIngestDocument,
        SpanIngestJsonContext.Default.SpanIngestDocument
      );

      httpResponseMessage.EnsureSuccessStatusCode();
      ActionLogEntry actionLogEntry = webApplication.Services.GetRequiredService<InspectorLog>().Snapshot().ShouldHaveSingleItem();
      actionLogEntry.RenderKind.ShouldBe(renderKind);
      actionLogEntry.ActionName.ShouldBe("Increment");
      actionLogEntry.StateTypeName.ShouldBe("CounterState");
      actionLogEntry.StoreId.ShouldBe("store-1");
      actionLogEntry.SnapshotJson.ShouldBe("""{"count":1}""");
    }

    private static async Task<HttpStatusCode> PostStatusAsync(string json) => (await PostAsync(json)).HttpStatusCode;

    private readonly record struct PostResult(HttpStatusCode HttpStatusCode, string Body);

    private static async Task<PostResult> PostAsync(string json)
    {
      (WebApplication webApplication, HttpClient sourceHttpClient) = await IngestHost.StartAsync();
      await using WebApplication startedWebApplication = webApplication;
      using HttpClient httpClient = sourceHttpClient;
      using StringContent stringContent = new(json, Encoding.UTF8, "application/json");
      using HttpResponseMessage httpResponseMessage = await httpClient.PostAsync(new Uri(SpanIngestEndpoint.Route, UriKind.Relative), stringContent);
      string body = await httpResponseMessage.Content.ReadAsStringAsync();
      return new PostResult(httpResponseMessage.StatusCode, body);
    }

    private static SpanIngestItem AppSpan(string actionName, long milliseconds = 0) =>
      new()
      {
        Name = "CounterState." + actionName,
        StartTimeUnixMilliseconds = milliseconds,
        Status = "Ok",
        Attributes = new Dictionary<string, string>
        {
          [InspectorCapture.ActionTagName] = actionName,
          [InspectorCapture.StateTypeTagName] = "CounterState"
        }
      };

    private sealed class ChunkedContent(byte[] bytes) : HttpContent
    {
      protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) =>
        stream.WriteAsync(bytes).AsTask();

      protected override bool TryComputeLength(out long length)
      {
        length = 0;
        return false;
      }
    }
  }

  file static class IngestHost
  {
  public static async Task<(WebApplication HostWebApplication, HttpClient SessionHttpClient)> StartAsync()
  {
    WebApplication webApplication = await TestHosts.StartStateAsync(serviceCollection => serviceCollection.AddGeneratedMediator<ClientPipeline>());
    return (webApplication, webApplication.GetTestClient());
  }
}
}
