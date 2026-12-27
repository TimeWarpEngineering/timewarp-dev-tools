#!/usr/bin/env -S dotnet --
#:sdk Microsoft.NET.Sdk.Web
#:package TimeWarp.Jaribu
#:package Shouldly
#:project $(SourceDirectory)timewarp-dev-tools-state/timewarp-dev-tools-state.csproj
#:property PublishAot=false

#region Purpose
// Proves the State panel's store choice: a pin holds, follow tracks live, untagged pins its own bucket.
// Ported from timewarp-state timewarp-state-devtools-tests.
#endregion

#region Design
// StoreSelection is pure over the ListStores result and the store choice, so these tests build the store list
// from an InspectorLog and do not start the inspector page.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace StoreSelection_
{
  using TimeWarp.DevTools.State;
  using TimeWarp.DevTools.State.Features.Inspector;

  [TestTag("State")]
  public class Effective_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<Effective_Given_>();

    private const string LiveStoreId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    private const string NewerLiveStoreId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";

    public static async Task NewerStoreArrives_Should_KeepThePin()
    {
      InspectorLog inspectorLog = new();
      inspectorLog.Add(Init(LiveStoreId, RenderKind.Interactive));
      StoreSelection.Effective(inspectorLog.ListStores(), StoreChoice.Pin(LiveStoreId)).ShouldBe(LiveStoreId);

      inspectorLog.Add(Init(NewerLiveStoreId, RenderKind.Interactive));
      StoreSelection.Effective(inspectorLog.ListStores(), StoreChoice.Pin(LiveStoreId)).ShouldBe(LiveStoreId);
      StoreSelection.Effective(inspectorLog.ListStores(), StoreChoice.Follow()).ShouldBe(NewerLiveStoreId);
      await Task.CompletedTask;
    }

    public static async Task StoreWithoutRenderTag_Should_CountAsLive()
    {
      InspectorLog inspectorLog = new();
      inspectorLog.Add(Init(LiveStoreId, RenderKind.Unknown));
      inspectorLog.Add(Init(NewerLiveStoreId, RenderKind.Prerender));

      StoreSelection.Effective(inspectorLog.ListStores(), StoreChoice.Follow()).ShouldBe(LiveStoreId);
      await Task.CompletedTask;
    }

    public static async Task UntaggedBucket_Should_DifferFromNoPin()
    {
      InspectorLog inspectorLog = new();
      inspectorLog.Add(Init("", RenderKind.Unknown));
      inspectorLog.Add(Init(LiveStoreId, RenderKind.Interactive));

      StoreSelection.Effective(inspectorLog.ListStores(), StoreChoice.Follow()).ShouldBe(LiveStoreId);
      StoreSelection.Effective(inspectorLog.ListStores(), StoreChoice.Untagged()).ShouldBe("");
      await Task.CompletedTask;
    }

    public static async Task PinnedStoreGone_Should_FollowTheDefault()
    {
      InspectorLog inspectorLog = new();
      inspectorLog.Add(Init(LiveStoreId, RenderKind.Interactive));
      StoreSelection.Effective(inspectorLog.ListStores(), StoreChoice.Pin(NewerLiveStoreId)).ShouldBe(LiveStoreId);

      inspectorLog.Clear();
      StoreSelection.Effective(inspectorLog.ListStores(), StoreChoice.Pin(LiveStoreId)).ShouldBe("");
      StoreSelection.Default(inspectorLog.ListStores()).ShouldBeNull();
      await Task.CompletedTask;
    }

    public static async Task PickerOptions_Should_RoundTripEachChoice()
    {
      StoreChoice.Follow().ToOption().ShouldBe("follow:");
      StoreChoice.Untagged().ToOption().ShouldBe("untagged:");
      StoreChoice.Pin(LiveStoreId).ToOption().ShouldBe(LiveStoreId);
      StoreChoice.FromOption(null).ShouldBe(StoreChoice.Follow());
      foreach (StoreChoice storeChoice in new[] { StoreChoice.Follow(), StoreChoice.Untagged(), StoreChoice.Pin(LiveStoreId) })
      {
        StoreChoice.FromOption(storeChoice.ToOption()).ShouldBe(storeChoice);
      }

      await Task.CompletedTask;
    }

    public static async Task FollowLiveHelp_Should_ComeFromOneSentence()
    {
      StoreSelection.FollowLiveHelp.ShouldBe(
        "Follow live follows the newest non-prerender store and switches when a newer one appears.");
      StoreSelection.PickerHelp.ShouldBe("Choose a store to pin. " + StoreSelection.FollowLiveHelp);
      await Task.CompletedTask;
    }

    private static ActionLogEntry Init(string storeId, RenderKind renderKind) =>
      new()
      {
        Name = "CounterState.init",
        ActionName = "init",
        StateTypeName = "CounterState",
        Status = "Ok",
        Sequence = 0,
        DurationMilliseconds = 1,
        StartTimeUtc = DateTime.UtcNow,
        SnapshotJson = """{"count":0}""",
        StoreId = storeId,
        RenderKind = renderKind
      };
  }
}
