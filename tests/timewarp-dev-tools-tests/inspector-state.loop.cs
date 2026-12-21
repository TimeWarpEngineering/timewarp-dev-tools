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
// Proves the inspector shows inspected-app spans and hides its own actions.
// Ported from timewarp-state timewarp-state-devtools-tests/inspector-loop-tests.cs.
#endregion

#region Design
// The host is a TestServer that registers the State plugin, in place of the old DevTools app.
// Ingest is the observation channel. UI actions go through this process's store and must not
// append a row. The plugin assembly does not reference telemetry, and its clone registry does
// contain InspectorState: that registration belongs to this process. The plugin is a library, so the
// mediator dispatch method is generated in the host (AddGeneratedMediator), not in the plugin
// assembly; the plugin assembly carries the action handlers and the generated clone.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace InspectorState_
{
  using System.Net;
  using System.Net.Http.Json;
  using System.Reflection;
  using System.Reflection.Metadata;
  using System.Reflection.PortableExecutable;
  using Microsoft.AspNetCore.Builder;
  using Microsoft.AspNetCore.Hosting;
  using Microsoft.AspNetCore.TestHost;
  using Microsoft.Extensions.DependencyInjection;
  using TimeWarp.DevTools.Shell;
  using TimeWarp.DevTools.State;
  using TimeWarp.DevTools.State.Features.Inspector;
  using TimeWarp.Mediator;
  using TimeWarp.Mediator.Generated;
  using TimeWarp.State;
  using TimeWarp.State.DevTools.Export;
  using TimeWarp.Features.Cloning;

  [TestTag("State")]
  public class Loop_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<Loop_Given_>();

    public static async Task IngestAndInspectorActions_Should_ShowInspectedActionsAndHideItsOwn()
    {
      await using InspectorHost inspectorHost = await InspectorHost.StartAsync();
      HttpClient httpClient = inspectorHost.HttpClient;

      HttpResponseMessage httpResponseMessage = await httpClient.PostAsJsonAsync
      (
        SpanIngestEndpoint.Route,
        AppSpan("IncrementCount", """{"Count":4}"""),
        SpanIngestJsonContext.Default.SpanIngestDocument
      );
      httpResponseMessage.EnsureSuccessStatusCode();
      (await httpResponseMessage.Content.ReadFromJsonAsync<int>()).ShouldBe(1);

      InspectorLog inspectorLog = inspectorHost.ServiceProvider.GetRequiredService<InspectorLog>();
      inspectorLog.Snapshot().Count.ShouldBe(1);
      inspectorLog.Snapshot()[0].SnapshotJson.ShouldBe("""{"Count":4}""");

      using IServiceScope serviceScope = inspectorHost.ServiceProvider.CreateScope();
      ISender<ClientPipeline> sender = serviceScope.ServiceProvider.GetRequiredService<ISender<ClientPipeline>>();
      await sender.Send(new InspectorState.SetFilterActionSet.Action("count"));
      await sender.Send(new InspectorState.SelectEntryActionSet.Action(1));
      await sender.Send(new InspectorState.NoteDataChangedActionSet.Action());
      await sender.Send(new InspectorState.TogglePauseActionSet.Action());

      IStore store = serviceScope.ServiceProvider.GetRequiredService<IStore>();
      InspectorState inspectorState = store.GetState<InspectorState>();
      inspectorState.Filter.ShouldBe("count");
      inspectorState.Paused.ShouldBeTrue();
      inspectorState.SelectedSequence.ShouldBe(1);
      Names(inspectorLog).ShouldBe(["IncrementCount"]);

      HttpResponseMessage whilePausedHttpResponseMessage = await httpClient.PostAsJsonAsync
      (
        SpanIngestEndpoint.Route,
        AppSpan("IncrementCount", """{"Count":5}"""),
        SpanIngestJsonContext.Default.SpanIngestDocument
      );
      whilePausedHttpResponseMessage.EnsureSuccessStatusCode();
      Names(inspectorLog).ShouldBe(["IncrementCount"]);

      await sender.Send(new InspectorState.TogglePauseActionSet.Action());
      store.GetState<InspectorState>().Paused.ShouldBeFalse();
      Names(inspectorLog).ShouldBe(["IncrementCount", "IncrementCount"]);

      HttpResponseMessage inspectorSpanHttpResponseMessage = await httpClient.PostAsJsonAsync
      (
        SpanIngestEndpoint.Route,
        InspectorSpan(),
        SpanIngestJsonContext.Default.SpanIngestDocument
      );
      inspectorSpanHttpResponseMessage.EnsureSuccessStatusCode();
      (await inspectorSpanHttpResponseMessage.Content.ReadFromJsonAsync<int>()).ShouldBe(0);
      Names(inspectorLog).ShouldBe(["IncrementCount", "IncrementCount"]);
      inspectorLog.Snapshot().ShouldAllBe(actionLogEntry => actionLogEntry.StateTypeName != InspectorCapture.InspectorStateTypeName);

      await sender.Send(new InspectorState.SelectStoreActionSet.Action("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));
      store.GetState<InspectorState>().SelectedStoreId.ShouldBe("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
      await sender.Send(new InspectorState.FollowDefaultStoreActionSet.Action());
      store.GetState<InspectorState>().SelectedStoreId.ShouldBeNull();
      await sender.Send(new InspectorState.SelectStoreActionSet.Action(""));
      store.GetState<InspectorState>().SelectedStoreId.ShouldBe("");

      await sender.Send(new InspectorState.ClearLogActionSet.Action());
      inspectorLog.Snapshot().ShouldBeEmpty();
      store.GetState<InspectorState>().SelectedSequence.ShouldBe(0);
      store.GetState<InspectorState>().SelectedStoreId.ShouldBeNull();
    }

    public static async Task BodyThatIsNotTheDocument_Should_Answer400()
    {
      await using InspectorHost inspectorHost = await InspectorHost.StartAsync();
      using StringContent stringContent = new("{", System.Text.Encoding.UTF8, "application/json");
      HttpResponseMessage httpResponseMessage = await inspectorHost.HttpClient.PostAsync(new Uri(SpanIngestEndpoint.Route, UriKind.Relative), stringContent);
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    public static async Task PluginAssembly_Should_RegisterInspectorStateWithoutTelemetry()
    {
      IState state = StateCloneRegistry.Clone(new InspectorState());
      state.ShouldBeOfType<InspectorState>();

      Assembly assembly = typeof(InspectorState).Assembly;
      assembly.GetReferencedAssemblies()
        .Select(assemblyName => assemblyName.Name)
        .ShouldNotContain("TimeWarp.State.Telemetry");

      IReadOnlyList<string> methods = MethodNames(assembly.Location);
      typeof(InspectorState.SetFilterActionSet.Handler).Assembly.ShouldBeSameAs(assembly);
      methods.ShouldContain(name => name.Contains("Clone_TimeWarp_DevTools_State_Features_Inspector_InspectorState", StringComparison.Ordinal));
      await Task.CompletedTask;
    }

    public static async Task TwoCircuits_Should_ToggleFromTheSharedPauseFlag()
    {
      await using InspectorHost inspectorHost = await InspectorHost.StartAsync();
      InspectorLog inspectorLog = inspectorHost.ServiceProvider.GetRequiredService<InspectorLog>();

      using IServiceScope serviceScope = inspectorHost.ServiceProvider.CreateScope();
      using IServiceScope tabBServiceScope = inspectorHost.ServiceProvider.CreateScope();
      ISender<ClientPipeline> sender = serviceScope.ServiceProvider.GetRequiredService<ISender<ClientPipeline>>();
      ISender<ClientPipeline> senderBSender = tabBServiceScope.ServiceProvider.GetRequiredService<ISender<ClientPipeline>>();

      await sender.Send(new InspectorState.TogglePauseActionSet.Action());
      inspectorLog.IsPaused.ShouldBeTrue();

      await senderBSender.Send(new InspectorState.TogglePauseActionSet.Action());
      inspectorLog.IsPaused.ShouldBeFalse();
      tabBServiceScope.ServiceProvider.GetRequiredService<IStore>().GetState<InspectorState>().Paused.ShouldBeFalse();
    }

    private static List<string> Names(InspectorLog inspectorLog) =>
      inspectorLog.Snapshot().Select(actionLogEntry => actionLogEntry.ActionName).ToList();

    private static SpanIngestDocument AppSpan(string actionName, string snapshotJson) =>
      new()
      {
        Spans =
        [
          new SpanIngestItem
          {
            Name = "CounterState." + actionName,
            Status = "Ok",
            DurationMilliseconds = 1.5,
            StartTimeUnixMilliseconds = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            Attributes = new Dictionary<string, string>
            {
              [InspectorCapture.ActionTagName] = actionName,
              [InspectorCapture.StateTypeTagName] = "CounterState"
            },
            Events =
            [
              new SpanIngestEvent
              {
                Name = InspectorCapture.SnapshotEventName,
                Attributes = new Dictionary<string, string>
                {
                  [InspectorCapture.SnapshotJsonTagName] = snapshotJson
                }
              }
            ]
          }
        ]
      };

    private static SpanIngestDocument InspectorSpan() =>
      new()
      {
        Spans =
        [
          new SpanIngestItem
          {
            Name = "InspectorState.SetFilterActionSet.Action",
            Status = "Ok",
            Attributes = new Dictionary<string, string>
            {
              [InspectorCapture.ActionTagName] = "SetFilter",
              [InspectorCapture.StateTypeTagName] = InspectorCapture.InspectorStateTypeName
            }
          },
          new SpanIngestItem
          {
            Name = "CounterState.IncrementCount",
            Status = "Ok",
            Attributes = new Dictionary<string, string>
            {
              [InspectorCapture.ActionTagName] = "IncrementCount",
              [InspectorCapture.StateTypeTagName] = "CounterState",
              [InspectorCapture.InspectorTagName] = "true"
            }
          }
        ]
      };

    private static IReadOnlyList<string> MethodNames(string assemblyPath)
    {
      using FileStream fileStream = File.OpenRead(assemblyPath);
      using PEReader pePEReader = new(fileStream);
      MetadataReader metadataReader = pePEReader.GetMetadataReader();
      List<string> names = [];
      foreach (TypeDefinitionHandle typeDefinitionHandle in metadataReader.TypeDefinitions)
      {
        TypeDefinition typeDefinition = metadataReader.GetTypeDefinition(typeDefinitionHandle);
        foreach (MethodDefinitionHandle methodDefinitionHandle in typeDefinition.GetMethods())
        {
          names.Add(metadataReader.GetString(metadataReader.GetMethodDefinition(methodDefinitionHandle).Name));
        }
      }

      return names;
    }
  }

  file sealed class InspectorHost : IAsyncDisposable
  {
    public WebApplication HostWebApplication { get; }
    public HttpClient HttpClient { get; }
    public IServiceProvider ServiceProvider => HostWebApplication.Services;

    private InspectorHost(WebApplication webApplication, HttpClient httpClient)
    {
      HostWebApplication = webApplication;
      HttpClient = httpClient;
    }

    public static async Task<InspectorHost> StartAsync()
    {
      WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
      webApplicationBuilder.WebHost.UseTestServer();
      webApplicationBuilder.AddTimeWarpDevTools(devToolsBuilder => devToolsBuilder.AddState());
      webApplicationBuilder.Services.AddGeneratedMediator<ClientPipeline>();

      WebApplication webApplication = webApplicationBuilder.Build();
      webApplication.MapTimeWarpDevTools();
      await webApplication.StartAsync();
      return new InspectorHost(webApplication, webApplication.GetTestClient());
    }

    public async ValueTask DisposeAsync()
    {
      HttpClient.Dispose();
      await HostWebApplication.DisposeAsync();
    }
  }
}
