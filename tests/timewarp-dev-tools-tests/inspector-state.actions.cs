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
// Proves InspectorState's row selection, store picker, and node toggles.
#endregion

#region Design
// The page only dispatches, so the store is the check. The shell owns the colour theme, so
// InspectorState has no theme actions. Roots start open, nested paths start closed, and diff paths
// start open.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace InspectorState_
{
  using TimeWarp.DevTools.TestSupport;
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

  [TestTag("State")]
  public class Actions_Given_
  {
    private const string StoreA = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    private const string StoreB = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Actions_Given_>();

    public static async Task SelectEntry_Should_PinThatRowsStore()
    {
      await using InspectorSession inspectorSession = await InspectorSession.OpenAsync();
      InspectorLog inspectorLog = inspectorSession.HostWebApplication.Services.GetRequiredService<InspectorLog>();
      inspectorLog.Add(Entry("Increment", StoreA));
      inspectorLog.Add(Entry("Untagged", ""));
      long first = inspectorLog.Snapshot()[0].Sequence;
      long second = inspectorLog.Snapshot()[1].Sequence;

      await inspectorSession.Sender.Send(new InspectorState.SelectEntryActionSet.Action(first));
      inspectorSession.Store.GetState<InspectorState>().SelectedSequence.ShouldBe(first);
      inspectorSession.Store.GetState<InspectorState>().SelectedStoreChoice.ShouldBe(StoreChoice.Pin(StoreA));

      await inspectorSession.Sender.Send(new InspectorState.SelectEntryActionSet.Action(second));
      inspectorSession.Store.GetState<InspectorState>().SelectedStoreChoice.ShouldBe(StoreChoice.Untagged());

      await inspectorSession.Sender.Send(new InspectorState.SelectStoreOptionActionSet.Action(StoreChoice.FromOption(StoreB)));
      await inspectorSession.Sender.Send(new InspectorState.SelectEntryActionSet.Action(0));
      inspectorSession.Store.GetState<InspectorState>().SelectedSequence.ShouldBe(0);
      inspectorSession.Store.GetState<InspectorState>().SelectedStoreChoice.ShouldBe(StoreChoice.Pin(StoreB));

      await inspectorSession.Sender.Send(new InspectorState.SelectEntryActionSet.Action(9999));
      inspectorSession.Store.GetState<InspectorState>().SelectedSequence.ShouldBe(9999);
      inspectorSession.Store.GetState<InspectorState>().SelectedStoreChoice.ShouldBe(StoreChoice.Pin(StoreB));
    }

    public static async Task Tabs_Should_KeepTheLastDefinedChoice()
    {
      await using InspectorSession inspectorSession = await InspectorSession.OpenAsync();
      inspectorSession.Store.GetState<InspectorState>().DetailTab.ShouldBe(DetailTab.State);
      inspectorSession.Store.GetState<InspectorState>().JsonView.ShouldBe(JsonView.Tree);

      await inspectorSession.Sender.Send(new InspectorState.SetDetailTabActionSet.Action(DetailTab.Manifest));
      await inspectorSession.Sender.Send(new InspectorState.SetJsonViewActionSet.Action(JsonView.Raw));
      await inspectorSession.Sender.Send(new InspectorState.SetDetailTabActionSet.Action((DetailTab)99));
      await inspectorSession.Sender.Send(new InspectorState.SetJsonViewActionSet.Action((JsonView)99));

      inspectorSession.Store.GetState<InspectorState>().DetailTab.ShouldBe(DetailTab.Manifest);
      inspectorSession.Store.GetState<InspectorState>().JsonView.ShouldBe(JsonView.Raw);
    }

    public static async Task SelectStoreOption_Should_DecodeThePickerAndClearTheRow()
    {
      await using InspectorSession inspectorSession = await InspectorSession.OpenAsync();
      InspectorLog inspectorLog = inspectorSession.HostWebApplication.Services.GetRequiredService<InspectorLog>();
      inspectorLog.Add(Entry("Increment", StoreA));
      long sequence = inspectorLog.Snapshot()[0].Sequence;

      await inspectorSession.Sender.Send(new InspectorState.SelectEntryActionSet.Action(sequence));
      await inspectorSession.Sender.Send(new InspectorState.SelectStoreOptionActionSet.Action(StoreChoice.FromOption(StoreB)));
      inspectorSession.Store.GetState<InspectorState>().SelectedStoreChoice.ShouldBe(StoreChoice.Pin(StoreB));
      inspectorSession.Store.GetState<InspectorState>().SelectedSequence.ShouldBe(0);

      await inspectorSession.Sender.Send(new InspectorState.SelectEntryActionSet.Action(sequence));
      await inspectorSession.Sender.Send(new InspectorState.SelectStoreOptionActionSet.Action(StoreChoice.FromOption("untagged:")));
      inspectorSession.Store.GetState<InspectorState>().SelectedStoreChoice.ShouldBe(StoreChoice.Untagged());
      inspectorSession.Store.GetState<InspectorState>().SelectedSequence.ShouldBe(0);

      await inspectorSession.Sender.Send(new InspectorState.SelectStoreOptionActionSet.Action(StoreChoice.FromOption("follow:")));
      inspectorSession.Store.GetState<InspectorState>().SelectedStoreChoice.ShouldBe(StoreChoice.Follow());

      await inspectorSession.Sender.Send(new InspectorState.SelectStoreOptionActionSet.Action(StoreChoice.FromOption(StoreA)));
      await inspectorSession.Sender.Send(new InspectorState.SelectStoreOptionActionSet.Action(StoreChoice.FromOption("")));
      inspectorSession.Store.GetState<InspectorState>().SelectedStoreChoice.ShouldBe(StoreChoice.Follow());
    }

    public static async Task ToggleNode_Should_UpdateTheInspectorState()
    {
      await using InspectorSession inspectorSession = await InspectorSession.OpenAsync();

      await inspectorSession.Sender.Send(new InspectorState.ToggleNodeActionSet.Action("CounterState"));
      await inspectorSession.Sender.Send(new InspectorState.ToggleNodeActionSet.Action("CounterState.Items"));
      InspectorState inspectorState = inspectorSession.Store.GetState<InspectorState>();
      inspectorState.IsNodeExpanded("CounterState").ShouldBeFalse();
      inspectorState.IsNodeExpanded("CounterState.Items").ShouldBeTrue();
      inspectorState.IsDiffNodeExpanded("CounterState").ShouldBeTrue();

      await inspectorSession.Sender.Send(new InspectorState.ToggleDiffNodeActionSet.Action("CounterState"));
      inspectorState = inspectorSession.Store.GetState<InspectorState>();
      inspectorState.IsDiffNodeExpanded("CounterState").ShouldBeFalse();
      inspectorState.IsNodeExpanded("CounterState").ShouldBeFalse();

      await inspectorSession.Sender.Send(new InspectorState.ToggleDiffNodeActionSet.Action("CounterState"));
      await inspectorSession.Sender.Send(new InspectorState.ToggleNodeActionSet.Action(""));
      inspectorState = inspectorSession.Store.GetState<InspectorState>();
      inspectorState.IsDiffNodeExpanded("CounterState").ShouldBeTrue();
      inspectorState.ExpandedNodes.ContainsKey("").ShouldBeFalse();
    }

    private static ActionLogEntry Entry(string actionName, string storeId) =>
      new()
      {
        Name = "CounterState." + actionName,
        ActionName = actionName,
        StateTypeName = "CounterState",
        Status = "Ok",
        Sequence = 0,
        DurationMilliseconds = 1,
        StartTimeUtc = DateTime.UtcNow,
        SnapshotJson = """{"Count":1}""",
        StoreId = storeId
      };
  }

  file sealed class InspectorSession : IAsyncDisposable
  {
  public WebApplication HostWebApplication { get; }
  public ISender<ClientPipeline> Sender { get; }
  public IStore Store { get; }
  private readonly IServiceScope HostServiceScope;

  private InspectorSession(WebApplication webApplication, IServiceScope serviceScope, ISender<ClientPipeline> sender, IStore store)
  {
    HostWebApplication = webApplication;
    HostServiceScope = serviceScope;
    Sender = sender;
    Store = store;
  }

  public static async Task<InspectorSession> OpenAsync()
  {
    WebApplication webApplication = await TestHosts.StartStateAsync(serviceCollection => serviceCollection.AddGeneratedMediator<ClientPipeline>());
    IServiceScope serviceScope = webApplication.Services.CreateScope();
    return new InspectorSession
    (
      webApplication,
      serviceScope,
      serviceScope.ServiceProvider.GetRequiredService<ISender<ClientPipeline>>(),
      serviceScope.ServiceProvider.GetRequiredService<IStore>()
    );
  }

  public async ValueTask DisposeAsync()
  {
    HostServiceScope.Dispose();
    await HostWebApplication.DisposeAsync();
  }
  }
}
