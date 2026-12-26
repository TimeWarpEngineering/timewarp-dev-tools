#!/usr/bin/env -S dotnet --
#:sdk Microsoft.NET.Sdk.Web
#:package TimeWarp.Jaribu
#:package Shouldly
#:package bunit
#:package TimeWarp.Mediator
#:package TimeWarp.Mediator.Generators
#:project $(SourceDirectory)timewarp-dev-tools-shell/timewarp-dev-tools-shell.csproj
#:project $(SourceDirectory)timewarp-dev-tools-state/timewarp-dev-tools-state.csproj
#:project $(TestsDirectory)timewarp-dev-tools-test-support/timewarp-dev-tools-test-support.csproj
#:property PublishAot=false

#region Purpose
// Exercise the State inspector with recorded actions and verify its rendered log cells.
#endregion

#region Design
// Use the plugin's shared log and generated mediator so clicks update the same view as ingest.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace Inspector_
{
  using AngleSharp.Dom;
  using Bunit;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.Hosting;
  using TimeWarp.DevTools.Shell;
  using TimeWarp.DevTools.State;
  using TimeWarp.DevTools.State.Components.Pages;
  using TimeWarp.DevTools.State.Features.Inspector;
  using TimeWarp.DevTools.TestSupport;
  using TimeWarp.Mediator.Generated;
  using TimeWarp.State;
  using TimeWarp.State.DevTools.Export;

  [TestTag("State")]
  public class Render_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<Render_Given_>();

    private const string StoreId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";

    public static async Task RecordedActions_Should_RenderCellsAndRespondToInspectorControls()
    {
      HostApplicationBuilder hostApplicationBuilder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
      hostApplicationBuilder.AddTimeWarpDevTools(devToolsBuilder => devToolsBuilder.AddState());
      hostApplicationBuilder.Services.AddGeneratedMediator<ClientPipeline>();
      await using BunitContext bunitContext = TestHosts.NewContext(hostApplicationBuilder.Services);
      InspectorLog inspectorLog = bunitContext.Services.GetRequiredService<InspectorLog>();
      inspectorLog.Add(Entry("Increment", """{"count":1}"""));
      inspectorLog.Add(Entry("Reset", """{"count":0}"""));

      IRenderedComponent<Inspector> renderedComponent = bunitContext.Render<Inspector>();
      CheckColumns(renderedComponent);
      CheckPicker(renderedComponent);

      renderedComponent.Find("[data-qa=row]").Click();
      renderedComponent.Find(".selected [data-col=action]").TextContent.ShouldBe("Increment");
      renderedComponent.Find("[data-qa=view-raw]").Click();
      renderedComponent.Find("[data-qa=snapshot]").TextContent.ShouldBe("""{"count":1}""");
      renderedComponent.Find("[data-qa=tab-action]").Click();
      renderedComponent.Find("[data-qa=detail] h2").TextContent.ShouldBe("Increment");
      renderedComponent.Find("[data-qa=store-id]").TextContent.ShouldBe(StoreId);
      renderedComponent.Find("[data-qa=tab-state]").Click();
      renderedComponent.Find("[data-qa=detail] h2").TextContent.ShouldBe("State after action");

      renderedComponent.Find("[data-qa=filter]").Input("reset");
      renderedComponent.FindAll("[data-qa=row] [data-col=action]").ShouldHaveSingleItem().TextContent.ShouldBe("Reset");
      renderedComponent.Find("[data-qa=pause]").Click();
      renderedComponent.Find("[data-qa=pause]").TextContent.Trim().ShouldBe("Resume");
      inspectorLog.Add(Entry("ResetAgain", """{"count":0}"""));
      renderedComponent.FindAll("[data-qa=row]").Count.ShouldBe(1);
      renderedComponent.Find("[data-qa=pause]").Click();
      renderedComponent.WaitForAssertion(() => renderedComponent.FindAll("[data-qa=row] [data-col=action]")
        .Select(element => element.TextContent).ShouldBe(["Reset", "ResetAgain"]));
    }

    public static async Task MissingSnapshot_Should_UseOnlyEarlierHistoryForTheDiffHint()
    {
      HostApplicationBuilder hostApplicationBuilder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
      hostApplicationBuilder.AddTimeWarpDevTools(devToolsBuilder => devToolsBuilder.AddState());
      hostApplicationBuilder.Services.AddGeneratedMediator<ClientPipeline>();
      await using BunitContext bunitContext = TestHosts.NewContext(hostApplicationBuilder.Services);
      InspectorLog inspectorLog = bunitContext.Services.GetRequiredService<InspectorLog>();
      inspectorLog.Add(Entry("Before", null));
      inspectorLog.Add(Entry("Increment", """{"count":1}"""));
      inspectorLog.Add(Entry("After", null));

      IRenderedComponent<Inspector> renderedComponent = bunitContext.Render<Inspector>();
      renderedComponent.Find("[data-qa=row]").Click();
      renderedComponent.Find("[data-qa=tab-diff]").Click();
      renderedComponent.Find("[data-qa=tab-diff]").GetAttribute("aria-selected").ShouldBe("true");
      renderedComponent.Find("[data-qa=tab-state]").GetAttribute("aria-selected").ShouldBe("false");
      renderedComponent.Find("[data-qa=detail]").TextContent.ShouldContain("Enable IncludeSnapshots");

      renderedComponent.FindAll("[data-qa=row]")[2].Click();
      renderedComponent.Find("[data-qa=diff-none]").TextContent.ShouldBe("No change was recorded.");
      renderedComponent.Find("[data-qa=detail]").TextContent.ShouldNotContain("Enable IncludeSnapshots");
    }

    private static void CheckColumns(IRenderedComponent<Inspector> renderedComponent)
    {
      string[] columns = ["time", "store", "runtime", "action", "state", "duration", "result"];
      IElement headerElement = renderedComponent.Find(".log-head[aria-hidden=true]");
      headerElement.Children.Select(element => element.GetAttribute("data-col")).ShouldBe(columns);
      headerElement.Children.Select(element => element.TextContent).ShouldBe(["Time", "Store", "Runtime", "Action", "State", "Duration", "Result"]);
      headerElement.QuerySelector("button").ShouldBeNull();
      renderedComponent.FindAll(".log-head + ul [data-qa=row]").Count.ShouldBe(2);
      foreach (IElement rowElement in renderedComponent.FindAll("[data-qa=row]"))
      {
        rowElement.Children.Select(element => element.GetAttribute("data-col")).ShouldBe(columns);
        rowElement.HasAttribute("aria-label").ShouldBeFalse();
        rowElement.GetAttribute("aria-describedby").ShouldBe(StoreBadge.InteractiveDescriptionId);
      }

      string time = DateTime.UnixEpoch.ToLocalTime().ToString("HH:mm:ss.fff", System.Globalization.CultureInfo.InvariantCulture);
      renderedComponent.Find("[data-qa=row]").Children.Select(element => element.TextContent)
        .ShouldBe([time, "live", "srv", "Increment", "CounterState", "2.5 ms", "Ok"]);
      renderedComponent.Find("[data-qa=runtime]").GetAttribute("title").ShouldBe(InspectorCapture.ServerRuntime);
      renderedComponent.Find(".row [data-col=action]").GetAttribute("title").ShouldBe("Increment");
      renderedComponent.Find(".row [data-col=state]").GetAttribute("title").ShouldBe("CounterState");
      IElement badgeElement = renderedComponent.Find(".row [data-col=store]");
      badgeElement.HasAttribute("aria-label").ShouldBeFalse();
      badgeElement.GetAttribute("title").ShouldBe(StoreBadge.Tooltip(StoreId, InspectorCapture.InteractiveRender));
      renderedComponent.Find("#" + StoreBadge.InteractiveDescriptionId).TextContent.ShouldBe(StoreBadge.InteractiveDescription);
      renderedComponent.Find("#" + StoreBadge.PrerenderDescriptionId).TextContent.ShouldBe(StoreBadge.PrerenderDescription);
      renderedComponent.Find("#" + StoreBadge.PrefixDescriptionId).TextContent.ShouldBe(StoreBadge.PrefixDescription);
      renderedComponent.Find("#" + StoreBadge.UntaggedDescriptionId).TextContent.ShouldBe(StoreBadge.UntaggedDescription);
    }

    private static void CheckPicker(IRenderedComponent<Inspector> renderedComponent)
    {
      renderedComponent.Find(".store-select .store-badge").TextContent.ShouldBe("live");
      renderedComponent.Find("#store-picker-label[for=store-picker]").TextContent.ShouldBe("Store");
      IElement pickerElement = renderedComponent.Find("#store-picker");
      pickerElement.GetAttribute("aria-labelledby").ShouldBe("store-picker-label");
      pickerElement.GetAttribute("aria-describedby").ShouldBe("store-picker-help");
      pickerElement.GetAttribute("title").ShouldBe(StoreSelection.PickerHelp);
      renderedComponent.Find("#store-picker-help").TextContent.ShouldBe(StoreSelection.FollowLiveHelp);
      renderedComponent.Find("#store-picker option").GetAttribute("title").ShouldBe(StoreSelection.FollowLiveHelp);
      renderedComponent.Find($"option[value='{StoreId}']").GetAttribute("title").ShouldBe(StoreBadge.Tooltip(StoreId, InspectorCapture.InteractiveRender));
    }

    private static ActionLogEntry Entry(string actionName, string? json) =>
      new()
      {
        Sequence = 0,
        Name = "CounterState." + actionName,
        ActionName = actionName,
        StateTypeName = "CounterState",
        Status = "Ok",
        DurationMilliseconds = 2.5,
        StartTimeUtc = DateTime.UnixEpoch,
        StoreId = StoreId,
        Render = InspectorCapture.InteractiveRender,
        Runtime = InspectorCapture.ServerRuntime,
        SnapshotJson = json
      };
  }
}
