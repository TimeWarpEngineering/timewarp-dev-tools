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
// Proves InspectorView reads the log the way the Inspector page did before the split.
// Ported from timewarp-state timewarp-state-devtools-tests/inspector-view-tests.cs.
#endregion

#region Design
// InspectorView is the page's only query: filtered rows, the selected row with its diff, the shown
// store, and the fold. These checks drive the state through actions so the view sees real choices.
// The host is a TestServer that registers the State plugin, in place of the old DevTools app.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace InspectorView_
{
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

  [TestTag("State")]
  public class Create_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<Create_Given_>();

    private const string StoreA = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";

    public static async Task FilterAndSelection_Should_FilterRowsAndPairTheSelectionWithItsDiff()
    {
      await using InspectorHost inspectorHost = await InspectorHost.StartAsync();
      InspectorLog inspectorLog = inspectorHost.ServiceProvider.GetRequiredService<InspectorLog>();
      inspectorLog.Add(Entry("Increment", """{"Count":1}"""));
      inspectorLog.Add(Entry("Increment", """{"Count":2}"""));
      inspectorLog.Add(Entry("Reset", """{"Count":0}"""));
      long second = inspectorLog.Snapshot()[1].Sequence;

      using IServiceScope serviceScope = inspectorHost.ServiceProvider.CreateScope();
      ISender<ClientPipeline> sender = serviceScope.ServiceProvider.GetRequiredService<ISender<ClientPipeline>>();
      IStore store = serviceScope.ServiceProvider.GetRequiredService<IStore>();

      InspectorView inspectorView = InspectorView.Create(inspectorLog, store.GetState<InspectorState>());
      inspectorView.Entries.Count.ShouldBe(3);
      inspectorView.SelectedActionLogEntry.ShouldBeNull();
      inspectorView.SelectedDiff.ShouldBeNull();
      inspectorView.StateAfterAction.ShouldBeFalse();
      inspectorView.StoreId.ShouldBe(StoreA);
      inspectorView.Folded.Single().Json.ShouldBe("""{"Count":0}""");

      await sender.Send(new InspectorState.SetFilterActionSet.Action("  incr  "));
      await sender.Send(new InspectorState.SelectEntryActionSet.Action(second));
      inspectorView = InspectorView.Create(inspectorLog, store.GetState<InspectorState>());
      inspectorView.Entries.Select(actionLogEntry => actionLogEntry.ActionName).ShouldBe(["Increment", "Increment"]);
      inspectorView.SelectedActionLogEntry.ShouldNotBeNull().Sequence.ShouldBe(second);
      InspectorView.ActionDiff actionDiff = inspectorView.SelectedDiff.ShouldNotBeNull();
      actionDiff.ActionLogEntry.ShouldBeSameAs(inspectorView.SelectedActionLogEntry);
      actionDiff.Result.Status.ShouldBe(StateDiff.Status.Changes);
      inspectorView.StateAfterAction.ShouldBeTrue();
      inspectorView.Folded.Single().Json.ShouldBe("""{"Count":2}""");
      inspectorView.States.ShouldBeEmpty();
    }

    public static async Task StoreMatchOrEmptyFilter_Should_KeepEveryState()
    {
      FoldedState foldedState = new() { StateTypeName = "CounterState", Sequence = 1, Json = "{}", Truncated = false };
      FoldedState weatherFoldedState = new() { StateTypeName = "WeatherState", Sequence = 2, Json = "{}", Truncated = false };
      IReadOnlyList<FoldedState> folded = [foldedState, weatherFoldedState];

      InspectorView.FilterStates(folded, [], StoreA, "").ShouldBeSameAs(folded);
      InspectorView.FilterStates(folded, [], StoreA, "weather").ShouldBe([weatherFoldedState]);
      InspectorView.FilterStates(folded, [], StoreA, "nothing").ShouldBeEmpty();
      await Task.CompletedTask;
    }

    private static ActionLogEntry Entry(string actionName, string snapshotJson) =>
      new()
      {
        Name = "CounterState." + actionName,
        ActionName = actionName,
        StateTypeName = "CounterState",
        Status = "Ok",
        Sequence = 0,
        DurationMilliseconds = 1,
        StartTimeUtc = DateTime.UtcNow,
        SnapshotJson = snapshotJson,
        SnapshotKind = InspectorCapture.SnapshotEventName,
        StoreId = StoreA,
        Render = "interactive"
      };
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
