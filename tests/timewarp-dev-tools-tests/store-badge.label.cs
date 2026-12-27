#!/usr/bin/env -S dotnet --
#:sdk Microsoft.NET.Sdk.Web
#:package TimeWarp.Jaribu
#:package Shouldly
#:project $(SourceDirectory)timewarp-dev-tools-state/timewarp-dev-tools-state.csproj
#:property PublishAot=false

#region Purpose
// Proves a store badge is short, stable, and matchable from the filter box.
// Ported from timewarp-state timewarp-state-devtools-tests.
#endregion

#region Design
// Label and hue are pure functions of the store id and the render tag, so these tests
// do not start the inspector page. Matching is by prefix so short filters narrow the log.
// An empty label uses the untagged explanation, not the prefix sentence.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace StoreBadge_
{
  using TimeWarp.DevTools.State.Features.Inspector;
  using TimeWarp.State.DevTools.Export;

  [TestTag("State")]
  public class Label_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<Label_Given_>();

    public static async Task RenderKindOrStoreId_Should_LabelTheKindOrTheIdPrefix()
    {
      StoreBadge.Label("aaaaaaaa-1111", RenderKind.Prerender).ShouldBe(StoreBadge.PrerenderLabel);
      StoreBadge.Label("bbbbbbbb-2222", RenderKind.Interactive).ShouldBe(StoreBadge.InteractiveLabel);
      StoreBadge.Label("cdef-rest", RenderKind.Unknown).ShouldBe("cdef");
      StoreBadge.Label("", RenderKind.Unknown).ShouldBe("");
      await Task.CompletedTask;
    }

    public static async Task OneStore_Should_KeepAStableHue()
    {
      const string storeId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
      int hue = StoreBadge.Hue(storeId);
      hue.ShouldBe(1);
      hue.ShouldBeGreaterThanOrEqualTo(0);
      hue.ShouldBeLessThan(StoreBadge.HueCount);
      StoreBadge.Hue("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb").ShouldBeGreaterThanOrEqualTo(0);
      await Task.CompletedTask;
    }

    public static async Task StoreIdOrBadgeFilter_Should_Match()
    {
      const string storeId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
      StoreBadge.Matches(storeId, RenderKind.Prerender, "pre").ShouldBeTrue();
      StoreBadge.Matches(storeId, RenderKind.Prerender, "AAAA").ShouldBeTrue();
      StoreBadge.Matches(storeId, RenderKind.Interactive, "live").ShouldBeTrue();
      StoreBadge.Matches(storeId, RenderKind.Unknown, "nope").ShouldBeFalse();
      StoreBadge.Matches(storeId, RenderKind.Unknown, "").ShouldBeTrue();
      await Task.CompletedTask;
    }

    public static async Task FilterInsideAStoreIdOrBadge_Should_NotMatch()
    {
      const string storeId = "791f2c3d-0000-4000-8000-00000000abcd";
      StoreBadge.Matches(storeId, RenderKind.Unknown, "791f").ShouldBeTrue();
      StoreBadge.Matches(storeId, RenderKind.Unknown, "abcd").ShouldBeFalse();
      StoreBadge.Matches(storeId, RenderKind.Unknown, "f").ShouldBeFalse();
      StoreBadge.Matches(storeId, RenderKind.Interactive, "liv").ShouldBeTrue();
      StoreBadge.Matches(storeId, RenderKind.Interactive, "ive").ShouldBeFalse();
      await Task.CompletedTask;
    }

    public static async Task PrerenderLiveAndPrefixBadges_Should_Explain()
    {
      StoreBadge.PrerenderDescription.ShouldBe(
        "Prerender: a short-lived server store created while rendering a page's HTML; discarded after the request.");
      StoreBadge.InteractiveDescription.ShouldBe("Live: an interactive store.");
      StoreBadge.PrefixDescription.ShouldBe("Store id prefix: render kind unknown.");

      StoreBadge.Description(RenderKind.Prerender).ShouldBe(StoreBadge.PrerenderDescription);
      StoreBadge.Description(RenderKind.Interactive).ShouldBe(StoreBadge.InteractiveDescription);
      StoreBadge.Description(RenderKind.Unknown).ShouldBe(StoreBadge.PrefixDescription);

      const string storeId = "cdef-rest-of-the-id";
      StoreBadge.Label(storeId, RenderKind.Unknown).ShouldBe("cdef");
      StoreBadge.Tooltip(storeId, RenderKind.Unknown).ShouldBe(StoreBadge.PrefixDescription + "\n" + storeId);
      StoreBadge.Tooltip("", RenderKind.Interactive).ShouldBe(StoreBadge.InteractiveDescription);
      StoreBadge.Tooltip(storeId, RenderKind.Prerender)
        .ShouldBe(StoreBadge.PrerenderDescription + "\n" + storeId);

      StoreBadge.Label(storeId, RenderKind.Prerender).ShouldBe(StoreBadge.PrerenderLabel);
      StoreBadge.Description(RenderKind.Prerender).ShouldBe(StoreBadge.PrerenderDescription);
      await Task.CompletedTask;
    }

    public static async Task EmptyBadge_Should_ExplainUntagged()
    {
      StoreBadge.UntaggedDescription.ShouldBe("Untagged: no store id.");
      StoreBadge.Label("", RenderKind.Unknown).ShouldBe("");
      StoreBadge.Tooltip("", RenderKind.Unknown).ShouldBe(StoreBadge.UntaggedDescription);
      StoreBadge.Tooltip("", RenderKind.Unknown).ShouldNotContain(StoreBadge.PrefixDescription);
      StoreBadge.DescriptionElementId("", RenderKind.Unknown).ShouldBe(StoreBadge.UntaggedDescriptionId);
      StoreBadge.DescriptionElementId("cdef-rest", RenderKind.Unknown).ShouldBe(StoreBadge.PrefixDescriptionId);
      StoreBadge.DescriptionElementId("id", RenderKind.Prerender).ShouldBe(StoreBadge.PrerenderDescriptionId);
      StoreBadge.DescriptionElementId("id", RenderKind.Interactive).ShouldBe(StoreBadge.InteractiveDescriptionId);
      StoreBadge.PrerenderDescriptionId.ShouldBe("store-badge-pre");
      StoreBadge.InteractiveDescriptionId.ShouldBe("store-badge-live");
      StoreBadge.PrefixDescriptionId.ShouldBe("store-badge-prefix");
      StoreBadge.UntaggedDescriptionId.ShouldBe("store-badge-untagged");
      await Task.CompletedTask;
    }

    public static async Task WasmAndServerRuntimes_Should_Label()
    {
      StoreBadge.RuntimeLabel(InspectorCapture.WasmRuntime).ShouldBe(StoreBadge.WasmLabel);
      StoreBadge.RuntimeLabel("WASM").ShouldBe(StoreBadge.WasmLabel);
      StoreBadge.RuntimeLabel(InspectorCapture.ServerRuntime).ShouldBe(StoreBadge.ServerLabel);
      StoreBadge.RuntimeLabel("").ShouldBe("");
      StoreBadge.RuntimeLabel("other").ShouldBe("");
      await Task.CompletedTask;
    }

    public static async Task RuntimeLabelPrefix_Should_Match()
    {
      const string storeId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
      StoreBadge.Matches(storeId, RenderKind.Unknown, "wasm", InspectorCapture.WasmRuntime).ShouldBeTrue();
      StoreBadge.Matches(storeId, RenderKind.Unknown, "was", InspectorCapture.WasmRuntime).ShouldBeTrue();
      StoreBadge.Matches(storeId, RenderKind.Unknown, "srv", InspectorCapture.ServerRuntime).ShouldBeTrue();
      StoreBadge.Matches(storeId, RenderKind.Unknown, "rv", InspectorCapture.ServerRuntime).ShouldBeFalse();
      StoreBadge.Matches(storeId, RenderKind.Unknown, "wasm", InspectorCapture.ServerRuntime).ShouldBeFalse();
      StoreBadge.Matches(storeId, RenderKind.Interactive, "live", InspectorCapture.WasmRuntime).ShouldBeTrue();
      await Task.CompletedTask;
    }
  }
}
